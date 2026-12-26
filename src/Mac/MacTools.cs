using System.Diagnostics;
using System.Xml.Linq;
namespace PromptPocket;
static class MacTools {
 public static string Exec(string command,IEnumerable<string> args,string? input=null){
  var s=new ProcessStartInfo(command){UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true,RedirectStandardInput=input!=null};
  foreach(var a in args)s.ArgumentList.Add(a);
  using var p=Process.Start(s)!;
  var err=p.StandardError.ReadToEndAsync();var output=p.StandardOutput.ReadToEndAsync();
  if(input!=null){p.StandardInput.Write(input);p.StandardInput.Close();}
  if(!p.WaitForExit(120000)){p.Kill();throw new Exception("Operation timed out.");}
  if(p.ExitCode!=0)throw new Exception(err.Result.Trim().Length==0?"The operation failed.":err.Result.Trim());
  return output.Result;
 }
 public static void Text(string text)=>Exec("/usr/bin/pbcopy",Array.Empty<string>(),text);
 public static byte[]? JPEG(string path){
  string tmp=Path.Combine(Library.Private,Guid.NewGuid().ToString("N")+".jpg");
  try{
   Exec("/usr/bin/sips",new[]{"-s","format","jpeg","--resampleHeightWidthMax","1350",path,"--out",tmp});
   return new FileInfo(tmp).Length<1800000?File.ReadAllBytes(tmp):null;
  }catch{return null;}finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static string Copy(List<Item> items,string mode="files"){
  if(items.Count==0)return "Nothing selected";
  if(mode=="text"&&items.Count==1&&items[0].Kind=="Note")Text(items[0].Description);
  else if(mode=="paths"||mode=="text")Text(string.Join("\n",items.Select(i=>i.Path)));
  else {
   const string script="""
   ObjC.import('AppKit');
   function run(argv) {
     var pb = $.NSPasteboard.generalPasteboard;
     var urls = $.NSMutableArray.alloc.init;
     for(var i=0; i<argv.length;i++) urls.addObject($.NSURL.fileURLWithPath(argv[i]));
     pb.clearContents;
     if (!pb.writeObjects(urls)) throw Error("Clipboard unavailable");
   }
   """;
   Exec("/usr/bin/osascript",new[]{"-l","JavaScript","-e",script}.Concat(items.Select(i=>i.Path)));
  }
  return $"Copied {items.Count} • Paste with ⌘V";
 }
 public static void OpenFolder(string? path=null){
  if(path==null)Exec("/usr/bin/open",new[]{Library.Inbox});
  else Exec("/usr/bin/open",new[]{"-R",path});
 }
 static string loginPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Library","LaunchAgents","local.promptpocket.desktop.plist");
 public static bool AtLogin=>File.Exists(loginPath);
 public static void SetLogin(bool on){
  if(!on){if(File.Exists(loginPath))File.Delete(loginPath);return;}
  var exe=Environment.ProcessPath!;
  if(exe.Contains("/AppTranslocation/")||!exe.Contains(".app/Contents/MacOS/"))throw new Exception("Move the app to Applications first.");
  Directory.CreateDirectory(Path.GetDirectoryName(loginPath)!);
  var doc=new XDocument(new XDeclaration("1.0","UTF-8",null),new XDocumentType("plist","-//Apple//DTD PLIST 1.0//EN","http://www.apple.com/DTDs/PropertyList-1.0.dtd",null),
   new XElement("plist",new XAttribute("version","1.0"),new XElement("dict",
    new XElement("key","Label"),new XElement("string","local.promptpocket.desktop"),
    new XElement("key","ProgramArguments"),new XElement("array",new XElement("string",exe),new XElement("string","--background")),
    new XElement("key","RunAtLoad"),new XElement("true"),
    new XElement("key","LimitLoadToSessionType"),new XElement("string","Aqua"))));
  doc.Save(loginPath);
 }
 public static void Connect(string vendor){
  var name=vendor=="Codex"?"codex":"claude";
  var home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
  var dirs=new[]{"/opt/homebrew/bin","/usr/local/bin",Path.Combine(home,".local","bin"),"/Applications/Codex.app/Contents/Resources",Path.Combine(home,"Applications/Codex.app/Contents/Resources")};
  var exe=dirs.Select(d=>Path.Combine(d,name)).FirstOrDefault(File.Exists);
  if(exe==null)throw new Exception("CLI not found. Use the manual settings below.");
  var args=new List<string>{"mcp","add"};
  if(name=="claude")args.AddRange(new[]{"--scope","user"});
  args.AddRange(new[]{"promptpocket","--",Environment.ProcessPath!,"--mcp"});
  Exec(exe,args);
 }
}
