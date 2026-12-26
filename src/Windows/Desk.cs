using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;
using QRCoder;
using static PromptPocket.Design;
namespace PromptPocket;
class Desk:Window {
 readonly Receiver receiver=new();
 readonly bool pick,preview;
 readonly TextBlock state=T("Starting…",12,Green,true), title=T("Inbox",30,Ink,true),counter=T("",13,Muted), selected=T("",15,Ink,true),toast=T("",12,Muted);
 readonly TextBox query=new(){BorderThickness=new Thickness(0),FontSize=15,VerticalContentAlignment=VerticalAlignment.Center,Background=B(White),Foreground=B(Ink)};
 readonly WrapPanel cards=new();
 readonly StackPanel nav=new();
 readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 List<Item> all=new(), shown=new();
 readonly HashSet<string> chosen=new();
 readonly Dictionary<string,BitmapSource> thumbs=new();
 int displayed=60;
 readonly Button copy,text,clear,transcribe;
 string kind="All";
 public List<Item> Result=new();
 public Desk(bool picker=false,List<Item>? sample=null){
  pick=picker;preview=sample!=null;Title=pick?"Select attachments • PromptPocket":"PromptPocket";
  Width=1080;Height=752;MinWidth=865;MinHeight=610;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  Background=B(Paper);FontFamily=new FontFamily("Segoe UI");TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  var layout=new DockPanel();Content=layout;
  var side=new DockPanel{Width=179};
  var brand=Stack(true,Logo(32).M(0,0,9),T("PromptPocket",18,Ink,true)).M(3,0,0,38);
  DockPanel.SetDock(brand,Dock.Top);side.Children.Add(brand);
  var foot=Stack(false,Btn(Stack(true,I("\uE8DA",16).M(0,0,10),T("Open folder",13)),()=>Reveal(Library.Inbox),"#F1F4EF",Ink,37,null).M(0,0,0,7),
   Box(Stack(false,Stack(true,I("\uE701",16).M(0,0,9),T("Local transfer",13,Ink,true)),state.M(0,7)),White,12,14,Line));
  if(!pick)foot.Children.Insert(0,Btn(Stack(true,I("\uE713",16).M(0,0,10),T("Preferences",13)),()=>DesktopSettings.Show(this),"#F1F4EF",Ink,37,null));
  DockPanel.SetDock(foot,Dock.Bottom);side.Children.Add(foot);
  nav.VerticalAlignment=VerticalAlignment.Top;side.Children.Add(nav);
  var slab=Box(side,"#F1F4EF",0);slab.Padding=new Thickness(17,27,17,20);DockPanel.SetDock(slab,Dock.Left);layout.Children.Add(slab);
  var body=new DockPanel().M(30,24,30,21);layout.Children.Add(body);
  var pair=Btn(Stack(true,I("\uE8EA",16).M(0,0,8),T("Pair phone",14,Green,true)),()=>Pair());
  FrameworkElement actions=pick?Btn("Cancel",Close):Stack(true,Btn("AI setup",()=>Setup()).M(0,0,9),pair);
  var top=Row(Stack(false,title,counter.M(1,4)),actions).M(0,0,0,21);
  var hint=T("Search a name, time, or try “last 3 photos”",14,Muted);
  hint.IsHitTestVisible=false;
  var holder=new Grid();holder.Children.Add(query);holder.Children.Add(hint);
  var search=new DockPanel();search.Children.Add(I("\uE721",17,Muted).M(0,0,12));search.Children.Add(holder);
  var field=Box(search,White,10,12,Line);
  var bar=Row(field,Btn("Select results",SelectShown,Soft,Green,44,null).M(10));
  var header=Stack(false,top,bar.M(0,0,0,19));DockPanel.SetDock(header,Dock.Top);body.Children.Add(header);
  copy=Primary(pick?"Use selected":"Copy files",()=>DoCopy(false));text=Btn("Copy paths",()=>DoCopy(true));clear=Btn("Clear",()=>{chosen.Clear();Refresh();},White,Muted,39,null);
  transcribe=Btn("Transcribe",()=>Voice(all.Single(i=>chosen.Contains(i.Id))),Soft,Green,39,null);
  var buttons=Stack(true,clear.M(0,0,6),transcribe.M(0,0,8),text.M(0,0,10),copy);
  if(pick)text.Visibility=Visibility.Collapsed;
  var bottom=Box(Row(Stack(false,selected,toast.M(0,4)),buttons),White,13,14,Line).M(0,16);
  DockPanel.SetDock(bottom,Dock.Bottom);body.Children.Add(bottom);
  scroll.Content=cards;body.Children.Add(scroll);
  scroll.SizeChanged+=(_,_)=>ResizeCards();
  query.TextChanged+=(_,_)=>{displayed=60;scroll.ScrollToTop();hint.Visibility=query.Text.Length>0?Visibility.Hidden:Visibility.Visible;Refresh();};
  query.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)SelectShown();};
  PreviewKeyDown+=(_,e)=>{
    if(e.Key==Key.Escape && pick){Close();return;}
    if(Keyboard.Modifiers!=ModifierKeys.Control)return;
    if(e.Key==Key.F){query.Focus();query.SelectAll();e.Handled=true;}
    if(!query.IsKeyboardFocusWithin && e.Key==Key.C){DoCopy(false);e.Handled=true;}
    if(!query.IsKeyboardFocusWithin && e.Key==Key.A){SelectShown();e.Handled=true;}
  };
  if(preview){
    all=sample!;state.Text="Ready on Wi-Fi";chosen.Add(all[0].Id);chosen.Add(all[1].Id);Refresh();return;
  }
  receiver.Received+=()=>Dispatcher.InvokeAsync(()=>{Reload();toast.Text="Received a new item";});
  SourceInitialized+=(_,_)=>Design.TitleBar(this);
  Loaded+=async (_,_)=>{
   Reload();if(pick){state.Text="Selecting files";return;}
   await receiver.Start();UpdateStatus();
   var pulse=new DispatcherTimer{Interval=TimeSpan.FromSeconds(10)};
   pulse.Tick+=(_,_)=>UpdateStatus();pulse.Start();
  };
  Closed+=(_,_)=>{if(!pick) _=receiver.Stop();};
  Activated+=(_,_)=>Reload();
 }
 void UpdateStatus(){
  state.Text=receiver.State=="Ready"?(Receiver.Addresses().Length>0?"Ready on this PC":"Waiting for LAN"):receiver.State;
  state.ToolTip=receiver.State;
 }
 void Reload(){if(preview)return;all=Library.All();chosen.IntersectWith(all.Select(i=>i.Id));Refresh();}
 void Reveal(string path){
  try{Process.Start(new ProcessStartInfo("explorer.exe",Directory.Exists(path)?$"\"{path}\"":$"/select,\"{path}\""){UseShellExecute=true});}catch(Exception e){toast.Text=e.Message;}
 }
 void ResizeCards(){
  double width=scroll.ViewportWidth;if(width<100)width=scroll.ActualWidth;if(width<100)width=790;
  var cols=Math.Max(2,Math.Floor((width+12)/225));
  foreach(FrameworkElement c in cards.Children)c.Width=Math.Floor(width/cols)-12;
  if(shown.Count==0&&cards.Children.Count>0)((FrameworkElement)cards.Children[0]).Width=width-5;
 }
 void SelectShown(){chosen.Clear();chosen.UnionWith(shown.Select(i=>i.Id));Refresh();}
 void Refresh(){
  nav.Children.Clear();
  foreach(var (type,label) in new[]{("All","Inbox"),("Photo","Photos"),("Video","Videos"),("Audio","Voice & audio"),("Note","Notes"),("File","Files")}){
   var active=kind==type;string c=active?Green:Muted;
   var content=Stack(true,I(Symbol(type),17,c).M(0,0,12),T(label,14,c,active));
   var tab=Btn(content,()=>{kind=type;title.Text=label;query.Clear();scroll.ScrollToTop();Refresh();},active?"#DCEBE2":"#F1F4EF",c,43,null).M(0,0,0,5);
   tab.HorizontalContentAlignment=HorizontalAlignment.Left;nav.Children.Add(tab);
  }
  shown=Library.Find(query.Text,all.Where(i=>kind=="All"||i.Kind==kind));
  counter.Text=shown.Count+" "+(shown.Count==1?"item":"items")+"   /   Newest first";
  cards.Children.Clear();
  foreach(var i in shown.Take(displayed))cards.Children.Add(Card(i));
  if(shown.Count>displayed)cards.Children.Add(Btn("Load more",()=>{displayed+=60;Refresh();}));
  if(shown.Count==0){
    var empty=Stack(false,Logo(50).M(0,0,0,16),T(all.Count==0?"Ready for your first file":"No matching items",20,Ink,true),T(all.Count==0?"Pair your phone, then capture or select something.":"Try a different name, time, or category.",14,Muted).M(0,7,0,19));
    if(all.Count==0&&!pick)empty.Children.Add(Primary("Set up phone",Pair));
    foreach(FrameworkElement e in empty.Children)e.HorizontalAlignment=HorizontalAlignment.Center;
    cards.Children.Add(empty.M(0,85));
  }
  int count=chosen.Count;int hidden=count-shown.Count(x=>chosen.Contains(x.Id));
  selected.Text=count==0?"No selection":$"{count} selected"+(hidden>0?$" ({hidden} hidden)":"");
  transcribe.Visibility=!pick&&count==1&&all.Any(i=>chosen.Contains(i.Id)&&i.Kind=="Audio")?Visibility.Visible:Visibility.Collapsed;
  toast.Text=count==0?"Click a card to select it":(pick?"Confirm to share paths":"Only selected items are copied");
  copy.IsEnabled=text.IsEnabled=clear.IsEnabled=count>0;
  text.Content=count==1&&all.Any(i=>chosen.Contains(i.Id)&&i.Kind=="Note")?"Copy text":"Copy paths";
  copy.Content=pick?"Use selected":count==1&&all.Any(i=>chosen.Contains(i.Id)&&i.Kind=="Photo")?"Copy image":"Copy files";
  ResizeCards();
 }
 Border Card(Item i){
  var active=chosen.Contains(i.Id);var (bg,fg)=Colors(i.Kind);
  var panel=new Grid{Height=126,ClipToBounds=true};
  FrameworkElement? visual=null;
  if(preview && i.Kind is "Photo" or "Video")visual=Preview.Art(i.Id);
  else if(i.Kind=="Photo" && (thumbs.GetValueOrDefault(i.Id)??Library.Thumb(i.Path)) is {} img){
   if(thumbs.Count>=120)thumbs.Remove(thumbs.Keys.First());thumbs[i.Id]=img;
   visual=new Image{Source=img,Stretch=Stretch.UniformToFill};
  }
  else if(i.Kind=="Audio")visual=Wave(fg);
  else if(i.Kind=="Note"){
   var nt=T(i.Description,15,fg,true).M(16,26,16,8);nt.TextWrapping=TextWrapping.Wrap;nt.MaxHeight=67;visual=nt;
  }
  else visual=Stack(false,I(Symbol(i.Kind),33,fg),T(Path.GetExtension(i.Name).TrimStart('.').ToUpperInvariant(),11,fg,true).M(0,5));
  if(visual is StackPanel)visual.HorizontalAlignment=HorizontalAlignment.Center;panel.Children.Add(visual);
  var mark=Box(active?I("\uE73E",13,White):null,active?Green:White,7,4,active?Green:"#C4D0C9").M(0,9,9);
  mark.Height=mark.Width=24;mark.HorizontalAlignment=HorizontalAlignment.Right;mark.VerticalAlignment=VerticalAlignment.Top;panel.Children.Add(mark);
  var badge=Box(I(Symbol(i.Kind),13,fg),White,7,6).M(9,9);badge.HorizontalAlignment=HorizontalAlignment.Left;badge.VerticalAlignment=VerticalAlignment.Top;panel.Children.Add(badge);
  var art=Box(panel,bg,9);art.SizeChanged+=(_,_)=>{if(art.ActualWidth>0)art.Clip=new RectangleGeometry(new Rect(0,0,art.ActualWidth,art.ActualHeight),9,9);};
  var label=Stack(false,T(i.Name,14,Ink,true),T(i.Detail,12,Muted).M(0,3)).M(6,9,5,5);
  var card=Box(Stack(false,art,label),active?"#F2FAF6":White,13,6,active?Green:Line).M(0,0,12,13);
  card.BorderThickness=new Thickness(active?2:1);card.Padding=new Thickness(active?5:6);
  card.Cursor=Cursors.Hand;card.ToolTip=i.Name+"\n"+i.Added.ToLocalTime()+"\nRight-click for details";
  card.MouseLeftButtonUp+=(_,_)=>{if(!chosen.Remove(i.Id))chosen.Add(i.Id);Refresh();};
  card.MouseEnter+=(_,_)=>card.BorderBrush=B(Green);card.MouseLeave+=(_,_)=>card.BorderBrush=B(active?Green:Line);
  var menu=new ContextMenu();
  void ActionItem(string label,Action a){var entry=new MenuItem{Header=label};entry.Click+=(_,_)=>a();menu.Items.Add(entry);}
  ActionItem("Show in folder",()=>Reveal(i.Path));ActionItem("Copy path",()=>{try{Library.Copy([i],"paths");toast.Text="Path copied";}catch(Exception e){toast.Text=e.Message;}});
  if(i.Kind=="Photo"||i.Kind=="Note")ActionItem("Preview",()=>ShowPreview(i));
  if(i.Kind=="Audio")ActionItem("Transcribe offline",()=>Voice(i));
  if(i.Kind=="Video"||i.Kind=="Audio")ActionItem("Play",()=>Play(i));
  card.ContextMenu=menu;
  card.MouseMove+=(_,ev)=>{if(ev.LeftButton==MouseButtonState.Pressed && active && Keyboard.IsKeyDown(Key.LeftShift)){
   var data=new DataObject(DataFormats.FileDrop,all.Where(it=>chosen.Contains(it.Id)).Select(it=>it.Path).ToArray());DragDrop.DoDragDrop(card,data,DragDropEffects.Copy);}};
  return card;
 }
 void Play(Item item){
  var w=Dialog(item.Name,720,item.Kind=="Audio"?215:520);
  var player=new MediaElement{Source=new Uri(item.Path),LoadedBehavior=MediaState.Manual,Stretch=Stretch.Uniform};
  var msg=T(item.Name,14,Ink,true);
  player.MediaFailed+=(_,_)=>msg.Text="Playback unavailable. Use Show in folder.";
  var controls=Row(msg,Stack(true,Btn("Play",player.Play),Btn("Pause",player.Pause).M(8),Btn("Restart",()=>{player.Position=TimeSpan.Zero;player.Play();}).M(8))).M(16,10,16,12);
  var panel=new DockPanel();DockPanel.SetDock(controls,Dock.Bottom);panel.Children.Add(controls);panel.Children.Add(player);
  w.Content=panel;w.Loaded+=(_,_)=>player.Play();w.Closed+=(_,_)=>player.Close();w.ShowDialog();
 }
 void Voice(Item item){
  var w=Dialog("Voice note",630,540);
  var message=Para("Transcribing on this PC…");
  var body=new TextBox{FontSize=16,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(12),Height=253,AcceptsReturn=true,BorderBrush=B(Line)};
  var languages=new ComboBox{ItemsSource=new[]{"Auto detect","English","Urdu"},SelectedIndex=0,Width=138,Height=38,VerticalContentAlignment=VerticalAlignment.Center,FontSize=14};
  var ok=Primary("Copy text",()=>{try{Clipboard.SetText(body.Text);message.Text="Copied. Paste your prompt with Ctrl+V.";}catch(Exception e){message.Text=e.Message;}});
  var run=Btn("Transcribe",()=>{});
  async void Start(){
   var lang=new[]{"auto","en","ur"}[languages.SelectedIndex];
   ok.IsEnabled=run.IsEnabled=languages.IsEnabled=false;message.Text="Transcribing on this PC…";
   try{body.Text=await Task.Run(()=>Speech.Transcribe(item.Path,lang));message.Text="Review the draft before copying. You can edit it here.";ok.IsEnabled=true;}
   catch(Exception e){message.Text=e.GetBaseException().Message;}
   finally{run.IsEnabled=languages.IsEnabled=true;}
  }
  run.Click+=(_,_)=>Start();
  w.Content=Stack(false,T(item.Name,21,Ink,true),message.M(0,8,0,14),body,Row(Stack(true,languages,run.M(8)),ok).M(0,17)).M(26,18,26,18);
  w.Loaded+=(_,_)=>Start();w.ShowDialog();
 }
 void ShowPreview(Item item){
  var w=Dialog(item.Name,760,570);
  if(item.Kind=="Note")w.Content=new TextBox{Text=item.Description,TextWrapping=TextWrapping.Wrap,IsReadOnly=true,FontSize=17,Padding=new Thickness(20),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  else w.Content=new Image{Source=Library.Thumb(item.Path,1400),Stretch=Stretch.Uniform};
  w.ShowDialog();
 }
 void DoCopy(bool asText){
  var items=all.Where(i=>chosen.Contains(i.Id)).ToList();if(items.Count==0)return;
  if(pick){Result=items;Close();return;}
  try{toast.Text=Library.Copy(items,asText?"text":"files");}catch(Exception e){toast.Text=e.Message;}
 }
 Window Dialog(string title,int w,int h)=>new(){Title=title,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=w,Height=h,Background=B(Paper),FontFamily=FontFamily,ResizeMode=ResizeMode.CanMinimize};
 static TextBlock Para(string s){var t=T(s,14,Muted);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;t.LineHeight=21;return t;}
 void Pair(){
  var ips=Receiver.Addresses();
  if(receiver.State!="Ready"||ips.Length==0){MessageBox.Show(this,receiver.State!="Ready"?receiver.State:"Connect Windows to the same private network as your phone.","Pair phone");return;}
  var w=Dialog("Phone setup",465,635);
  var ip=new ComboBox{ItemsSource=ips,SelectedIndex=0,Height=32,FontSize=15,VerticalContentAlignment=VerticalAlignment.Center};
  var qr=new Image{Width=278,Height=278,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center};RenderOptions.SetBitmapScalingMode(qr,BitmapScalingMode.NearestNeighbor);
  var label=T("",22,Ink,true);var desc=Para("");bool install=false,iphone=false;
  void Update(bool first,bool browser=false){
   install=first;iphone=browser;receiver.StopInstall();
   string addr=(string)ip.SelectedItem;
   label.Text=browser?"Send from iPhone":first?"Install on Android":"Connect your phone";
   desc.Text=browser?"Unencrypted HTTP. Use trusted private Wi-Fi only. Scan with Camera and open Safari. Keep both windows open. QR valid for 10 minutes.":first?"Scan with the phone’s regular camera on trusted Wi-Fi. The APK link works for 5 minutes while this window stays open.":"Open PromptPocket on Android and tap Pair PC. Scan this code inside the app. Keep this pairing code private.";
   using var data=QRCodeGenerator.GenerateQrCode(browser?receiver.IPhone(addr):first?receiver.Install(addr):receiver.Pair(addr),QRCodeGenerator.ECCLevel.M);
   using var png=new PngByteQRCode(data);using var stream=new MemoryStream(png.GetGraphic(10));
   var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=stream;bmp.EndInit();qr.Source=bmp;
  }
  var apk=Btn("Install APK",()=>Update(true));apk.IsEnabled=File.Exists(receiver.Apk);
  var tabs=Stack(true,apk,Btn("Android",()=>Update(false)).M(10),Btn("iPhone",()=>Update(false,true)).M(10));
  ip.SelectionChanged+=(_,_)=>Update(install,iphone);
  var revoke=Btn("Revoke phone access",()=>{
    if(MessageBox.Show(w,"All paired devices will need to scan a new code. Continue?","Revoke access",MessageBoxButton.YesNo)==MessageBoxResult.Yes){receiver.Forget();Update(false);}
  },Paper,Muted,35,null);
  w.Content=Stack(false,tabs.M(0,0,0,15),label,desc.M(0,7,0,10),ip,qr.M(0,8),revoke).M(28,10,28,10);
  w.Closed+=(_,_)=>receiver.StopInstall();Update(false);w.ShowDialog();
 }
 void Setup(){
  var w=Dialog("AI setup",602,605);string path=Environment.ProcessPath!;
  string toml="[mcp_servers.promptpocket]\ncommand = '"+path+"'\nargs = [\"--mcp\"]";
  string json=JsonSerializer.Serialize(new{mcpServers=new{promptpocket=new{command=path,args=new[]{"--mcp"}}}},new JsonSerializerOptions{WriteIndented=true});
  var status=Para("Choose a connector or copy the settings for manual setup.");
  async void Connect(bool codex){
   string name=codex?"Codex":"Claude Code";
   if(MessageBox.Show(w,"Register PromptPocket as a local MCP server for "+name+"? It will be able to request synced files, image previews, clipboard actions and voice transcripts.","Connect "+name,MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
   try{
    status.Text="Connecting "+name+"…";
    string script=codex?"""
      $ErrorActionPreference='Stop'
      $exe=(Get-Command codex.exe -ErrorAction SilentlyContinue).Source
      if(!$exe){$exe=Join-Path (Get-AppxPackage OpenAI.Codex | Select-Object -First 1).InstallLocation 'app\resources\codex.exe'}
      if(!(Test-Path -LiteralPath $exe)){exit 1}
      & $exe mcp add promptpocket -- $env:PP_APP --mcp
      exit $LASTEXITCODE
      """:"""
      $ErrorActionPreference='Stop'
      $exe=(Get-Command claude.exe,claude.cmd -ErrorAction SilentlyContinue | Select-Object -First 1).Source
      if(!$exe){exit 1}
      & $exe mcp add --scope user promptpocket -- $env:PP_APP --mcp
      exit $LASTEXITCODE
      """;
    var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory};
    psi.Environment["PP_APP"]=path;
    psi.ArgumentList.Add("-NoProfile");psi.ArgumentList.Add("-NonInteractive");psi.ArgumentList.Add("-Command");psi.ArgumentList.Add(script);
    using var proc=Process.Start(psi)!;await proc.WaitForExitAsync();
    status.Text=proc.ExitCode==0?"Connected. Restart "+name+" to load PromptPocket.":"Could not register. Check for an existing entry or copy the settings.";
   }catch{status.Text="Could not run the connector. Copy the settings below instead.";}
  }
  Button Clip(string name,string s)=>Btn(name,()=>{try{Clipboard.SetText(s);status.Text="Copied "+name+" settings";}catch(Exception e){status.Text=e.Message;}});
  w.Content=Stack(false,T("Use with an AI tool",25,Ink,true),Para("Connect a local command-line tool once, then restart it. Other apps with MCP over stdio can use the settings below.").M(0,10,0,16),
    Stack(true,Primary("Connect Codex",()=>Connect(true)),Primary("Connect Claude Code",()=>Connect(false)).M(10)),
    Stack(true,Clip("Codex TOML",toml),Clip("MCP JSON",json).M(10)).M(0,11),status.M(0,10,0,22),
    Box(Stack(false,T("Try a prompt",15,Ink,true),Para("“Use PromptPocket to inspect my last 3 photos.”\n“Open the PromptPocket picker and let me choose.”").M(0,7)),Soft,12,16),
    Para("Connected tools can request synced files. Grant access only to tools you trust. Attachment and media support depend on the tool. You can also paste copied files, copy paths, or Shift-drag a selection.").M(0,19)).M(30,18,30,18);
  w.ShowDialog();
 }
}

