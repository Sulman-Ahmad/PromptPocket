global using System.IO;
global using System.Text;
global using System.Text.Json;
#if WINDOWS
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
#endif
global using System.Text.RegularExpressions;
using System.Globalization;
using System.Collections.Specialized;
using System.Security.Cryptography;
namespace PromptPocket;
record Item(string Id,string Name,string Path,string Kind,DateTime Added,long Bytes) {
 public string Detail => Added.ToLocalTime().ToString("h:mm tt")+"   ·   "+(Bytes>1048576?$"{Bytes/1048576d:0.#} MB":$"{Math.Max(1,Bytes/1024)} KB");
 public string Description => Kind=="Note" ? File.ReadAllText(Path) : Name;
}
static class Library {
 public static readonly string AppDir=AppContext.BaseDirectory;
#if WINDOWS
 public static readonly string Root=File.Exists(Path.Combine(AppDir,"installed.flag"))?Path.GetFullPath(Path.Combine(AppDir,"..")):AppDir;
#else
 public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Library","Application Support","PromptPocket");
#endif
 public static readonly string Inbox=Path.Combine(Root,"Inbox");
 public static readonly string Private=Path.Combine(Root,".private");
 public static readonly string Index=Path.Combine(Private,"Items");
 public static void Init(){
  Directory.CreateDirectory(Inbox);Directory.CreateDirectory(Index);
  if(!OperatingSystem.IsWindows()){
    foreach(var folder in new[]{Root,Inbox,Private,Index})File.SetUnixFileMode(folder,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
  }
 }
 public static string KindOf(string path)=>Path.GetExtension(path).ToLowerInvariant() switch{
 ".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp" or ".heic" or ".heif" or ".gif" or ".avif"=>"Photo",
 ".mp4" or ".mov" or ".mkv" or ".webm" or ".3gp" or ".avi" or ".m4v"=>"Video",
 ".mp3" or ".wav" or ".aac" or ".m4a" or ".ogg" or ".flac" or ".opus" or ".amr"=>"Audio",
 _=>"File"};
 public static string Safe(string value) {
   var s=Regex.Replace(value,@"[\x00-\x1F<>:""/\\|?*\u202A-\u202E\u2066-\u2069]","_").Trim(' ','.');
   if(s.Length>115)s=s[^115..];
   if(s.Length==0||Regex.IsMatch(s,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))s="item_"+s;
   return s;
 }
 public static List<Item> All(){
  var items=new List<Item>();
  foreach(var f in Directory.EnumerateFiles(Index,"*.json")){
   try{var it=JsonSerializer.Deserialize<Item>(File.ReadAllText(f)); if(it!=null){
     string rel=Path.Combine(Path.GetFileName(Path.GetDirectoryName(it.Path))!,Path.GetFileName(it.Path));
     string dest=Path.GetFullPath(Path.Combine(Inbox,rel));
     if(dest.StartsWith(Inbox+Path.DirectorySeparatorChar,StringComparison.Ordinal)&&File.Exists(dest))items.Add(it with {Path=dest});
   }}catch{}
  }
  return items.OrderByDescending(i=>i.Added).ToList();
 }
 public static string? Type(string t)=>t.ToLowerInvariant() switch {
  "photos" or "photo" or "pictures" or "picture" or "images" or "image" or "pics"=>"Photo",
  "videos" or "video"=>"Video","audio" or "recordings" or "voice" or "voice notes"=>"Audio",
  "notes" or "note" or "prompts"=>"Note","files" or "file"=>"File",_=>null};
 public static List<Item> Find(string query, IEnumerable<Item>? source=null){
  IEnumerable<Item> data=source??All();
  var q=query.Trim();
  var n=Regex.Match(q,@"^(?:last|latest|recent)\s+(\d{1,3})(?:\s+(.+))?$",RegexOptions.IgnoreCase);
  if(n.Success){
   var tail=n.Groups[2].Value.ToLowerInvariant();
   var kind=Type(tail);
   if(kind!=null)data=data.Where(x=>x.Kind==kind);
   else if(tail!="" && tail!="items") data=data.Where(x=>x.Name.Contains(tail,StringComparison.OrdinalIgnoreCase));
   return data.Take(int.Parse(n.Groups[1].Value)).ToList();
  }
  if(q!=""){
   var kind=Type(q);
   if(kind!=null)data=data.Where(x=>x.Kind==kind);
   else data=data.Where(x=>x.Name.Contains(q,StringComparison.OrdinalIgnoreCase)||x.Id.Equals(q,StringComparison.OrdinalIgnoreCase)||x.Added.ToLocalTime().ToString("yyyy-MM-dd HH:mm h:mm tt",CultureInfo.InvariantCulture).Contains(q,StringComparison.OrdinalIgnoreCase));
  }
  return data.ToList();
 }
#if WINDOWS
 public static BitmapSource? Thumb(string path,int width=450){
  try{
   using var fs=File.OpenRead(path);
   int rotation=1;
   if(Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg"){
    try{
     var decoder=BitmapDecoder.Create(fs,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
     if(decoder.Frames[0].Metadata is BitmapMetadata m && m.GetQuery("/app1/ifd/{ushort=274}") is ushort o) rotation=o;
    }catch{}
    fs.Position=0;
   }
   var b=new BitmapImage(); b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;
   b.Rotation=rotation switch{3=>Rotation.Rotate180,6=>Rotation.Rotate90,8=>Rotation.Rotate270,_=>Rotation.Rotate0};
   if(width>0)b.DecodePixelWidth=width;b.StreamSource=fs;b.EndInit();b.Freeze();return b;
  }catch{return null;}
 }
 public static string Copy(List<Item> items,string mode="files"){
  if(items.Count==0)return "Nothing selected";
  var data=new DataObject();
  if(mode=="text" && items.Count==1 && items[0].Kind=="Note") data.SetText(items[0].Description);
  else if(mode=="paths"||mode=="text")data.SetText(string.Join(Environment.NewLine,items.Select(i=>i.Path)));
  else {
    var paths=new StringCollection();paths.AddRange(items.Select(x=>x.Path).ToArray());data.SetFileDropList(paths);
    if(items.Count==1 && items[0].Kind=="Photo" && Thumb(items[0].Path,0) is {} bmp){
     data.SetImage(bmp);
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));var ms=new MemoryStream();png.Save(ms);ms.Position=0;data.SetData("PNG",ms);
    }
  }
  Clipboard.SetDataObject(data,true);
  return $"Copied {items.Count} • Paste with Ctrl+V";
 }
#else
 public static string Copy(List<Item> items,string mode="files")=>MacTools.Copy(items,mode);
#endif
}
