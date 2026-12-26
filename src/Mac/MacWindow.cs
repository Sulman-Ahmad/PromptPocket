using QRCoder;
using Avalonia.Input;
namespace PromptPocket;

class MacWindow:Window {
 readonly Receiver receiver=new();
 readonly bool picker,validate;
 bool started,dark,rendering;
 internal bool AllowClose;
 string kind="All",search="";
 List<Item> items=new(),shown=new();
 readonly HashSet<string> selected=new();
 readonly Dictionary<string,Bitmap> thumbs=new();
 WrapPanel tiles=new();
 TextBlock state=new(),count=new(),note=new(),sel=new();
 TextBox find=new();
 Button copy=new(),paths=new(),voice=new();
 int limit=60;
 IBrush Color(string light,string night)=>Brush.Parse(dark?night:light);
 IBrush canvas=>Color("#FAFBF9","#111B1B");
 IBrush rail=>Color("#EFF4F0","#162323");
 IBrush white=>Color("#FFFFFF","#202F30");
 IBrush text=>Color("#172F30","#EEF5F2");
 IBrush muted=>Color("#546C68","#AFBFBC");
 IBrush accent=>Color("#11675C","#80DCC4");
 IBrush pale=>Color("#DFEEE6","#264740");
 IBrush line=>Color("#DBE5DE","#394D4B");
 static Thickness M(double left=0,double top=0,double right=0,double bottom=0)=>new(left,top,right,bottom);
 TextBlock T(string s,double size=14,IBrush? col=null,bool bold=false)=>new(){Text=s,FontSize=size,Foreground=col??text,FontWeight=bold?FontWeight.SemiBold:FontWeight.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 TextBlock Body(string s){var t=T(s,14,muted);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=21;t.TextTrimming=TextTrimming.None;return t;}
 StackPanel Stack(bool row,double gap,params Control[] list){
  var p=new StackPanel{Orientation=row?Orientation.Horizontal:Orientation.Vertical,Spacing=gap,VerticalAlignment=VerticalAlignment.Center};
  foreach(var e in list)p.Children.Add(e);return p;
 }
 Border Box(Control c,IBrush b,int pad=12,bool border=false)=>new(){Child=c,Background=b,CornerRadius=new CornerRadius(13),Padding=new Thickness(pad),BorderThickness=new Thickness(border?1:0),BorderBrush=line};
 DockPanel Ends(Control l,Control r){
  var dock=new DockPanel();DockPanel.SetDock(r,Dock.Right);dock.Children.Add(r);dock.Children.Add(l);return dock;
 }
 Button Btn(string label,Action fn,bool primary=false,bool tint=false){
  var b=new Button{Content=label,Background=primary?accent:tint?pale:white,Foreground=primary?canvas:tint?accent:text,CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(tint||primary?0:1),BorderBrush=line,FontWeight=FontWeight.SemiBold,Height=39,Padding=new Thickness(14,0),HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Cursor=new Cursor(StandardCursorType.Hand)};
  b.Click+=(_,_)=>Guard(fn);return b;
 }
 void Guard(Action fn){try{fn();}catch(Exception e){note.Text=e.Message;}}
 public MacWindow(bool pick,bool check){
  picker=pick;validate=check;
  Title=pick?"Select attachments • PromptPocket":"PromptPocket";Width=1080;Height=745;MinWidth=900;MinHeight=610;
  WindowStartupLocation=WindowStartupLocation.CenterScreen;Icon=new WindowIcon(PocketApp.IconPath);
  if(!validate)items=Library.All();
  else{
   string[] names={"Voice memo.m4a","Field test.mp4","Enclosure.zip","Prototype.jpg","Drawing.pdf","Sensor data.csv"};
   items=names.Select((s,i)=>new Item(i.ToString(),s,PocketApp.IconPath,Library.KindOf(s),DateTime.Today.AddHours(14).AddMinutes(35-i*3),530000+i*380000)).ToList();
   selected.Add("0");selected.Add("1");
  }
  Build();ActualThemeVariantChanged+=(_,_)=>{if(!rendering&&dark!=(ActualThemeVariant==ThemeVariant.Dark))Build();};
  receiver.Received+=()=>Dispatcher.UIThread.Post(()=>{Reload();note.Text="Received a new item";});
  Opened+=async (_,_)=>{
   if(started||picker||validate)return;started=true;
   await receiver.Start();Status();
   var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
   timer.Tick+=(_,_)=>Status();timer.Start();
  };
  Activated+=(_,_)=>{if(!validate)Reload();};
  PropertyChanged+=(_,e)=>{if(e.Property==WindowStateProperty&&WindowState==WindowState.Minimized&&!picker&&!validate)Dispatcher.UIThread.Post(Hide);};
  Closing+=(_,e)=>{if(!picker&&!validate&&!AllowClose&&e.CloseReason==WindowCloseReason.WindowClosing){e.Cancel=true;Hide();}};
  Closed+=(_,_)=>{if(started)_=receiver.Stop();};
  KeyDown+=(_,e)=>{
   if(e.Key==Key.Escape&&picker){Close();return;}
   if(!e.KeyModifiers.HasFlag(KeyModifiers.Meta))return;
   if(e.Key==Key.F){find.Focus();find.SelectAll();e.Handled=true;}
   if(find.IsFocused)return;
   if(e.Key==Key.C){Guard(()=>Copy(false));e.Handled=true;}
   if(e.Key==Key.A){SelectResults();e.Handled=true;}
  };
 }
 void Status(){state.Text=validate?"Ready on Wi-Fi":picker?"Choosing items":receiver.State=="Ready"?(Receiver.Addresses().Length>0?"Ready on this Mac":"Waiting for LAN"):receiver.State;}
 public void Restore(){Show();WindowState=WindowState.Normal;Activate();Reload();}
 void Reload(){items=Library.All();selected.IntersectWith(items.Select(i=>i.Id));Refresh();}
 void Build(){
  rendering=true;dark=ActualThemeVariant==ThemeVariant.Dark;Background=canvas;
  var sidebar=new DockPanel{Width=188};
  var logo=new Image{Source=new Bitmap(PocketApp.IconPath),Width=34,Height=34};
  var brand=Stack(true,10,logo,T("PromptPocket",18,text,true));brand.Margin=M(4,0,0,37);
  DockPanel.SetDock(brand,Dock.Top);sidebar.Children.Add(brand);
  state=T("",12,accent,true);Status();var info=Box(Stack(false,6,T("Local transfer",13,text,true),state),white,14,true);
  var prefs=Btn("Preferences",Settings);var folder=Btn("Open folder",()=>MacTools.OpenFolder());
  prefs.HorizontalAlignment=folder.HorizontalAlignment=HorizontalAlignment.Stretch;
  var foot=Stack(false,9,prefs,folder,info);DockPanel.SetDock(foot,Dock.Bottom);sidebar.Children.Add(foot);
  var nav=Stack(false,6);nav.VerticalAlignment=VerticalAlignment.Top;
  string heading="Inbox";
  foreach(var (k,name) in new[]{("All","Inbox"),("Photo","Photos"),("Video","Videos"),("Audio","Voice & audio"),("Note","Notes"),("File","Files")}){
   bool active=kind==k;if(active)heading=name;
   var btn=Btn(name,()=>{kind=k;search="";limit=60;Build();},false,active);
   if(!active){btn.Background=rail;btn.Foreground=muted;btn.BorderThickness=new Thickness(0);}
   btn.HorizontalContentAlignment=HorizontalAlignment.Left;btn.HorizontalAlignment=HorizontalAlignment.Stretch;nav.Children.Add(btn);
  }
  sidebar.Children.Add(nav);
  var shell=new DockPanel();var aside=Box(sidebar,rail,18);aside.Padding=M(17,27,17,21);aside.CornerRadius=new CornerRadius(0);
  DockPanel.SetDock(aside,Dock.Left);shell.Children.Add(aside);
  var main=new DockPanel{Margin=M(26,24,26,20)};shell.Children.Add(main);
  count=T("",13,muted);
  Control actions=picker?Btn("Cancel",Close):Stack(true,9,Btn("AI setup",Setup),Btn("Pair phone",Pair,true));
  var header=Ends(Stack(false,4,T(heading,29,text,true),count),actions);
  find=new TextBox{Watermark="Search a name, time, or try “last 3 photos”",Text=search,Background=white,CornerRadius=new CornerRadius(10),FontSize=15,VerticalContentAlignment=VerticalAlignment.Center,Height=43,Margin=M(0,0,10,0),Foreground=text,BorderBrush=line};
  find.TextChanged+=(_,_)=>{if(!rendering){search=find.Text??"";limit=60;Refresh();}};
  find.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)SelectResults();};
  var top=Stack(false,21,header,Ends(find,Btn("Select results",SelectResults,false,true)));top.Margin=M(0,0,0,17);DockPanel.SetDock(top,Dock.Top);main.Children.Add(top);
  sel=T("",15,text,true);note=T("",12,muted);
  paths=Btn("Copy paths",()=>Copy(true));paths.IsVisible=!picker;
  voice=Btn("Transcribe",Transcribe,false,true);copy=Btn(picker?"Use selected":"Copy files",()=>Copy(false),true);
  var bottom=Box(Ends(Stack(false,4,sel,note),Stack(true,8,Btn("Clear",()=>{selected.Clear();Refresh();}),voice,paths,copy)),white,14,true);
  bottom.Margin=M(0,16);DockPanel.SetDock(bottom,Dock.Bottom);main.Children.Add(bottom);
  tiles=new WrapPanel{Orientation=Orientation.Horizontal};
  var viewer=new ScrollViewer{Content=tiles,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled};
  viewer.SizeChanged+=(_,e)=>Fit(e.NewSize.Width);main.Children.Add(viewer);
  Content=shell;Refresh();rendering=false;
 }
 void Fit(double width){
  if(width<300)width=760;
  var cols=Math.Max(2,Math.Floor((width-14)/222));
  foreach(var child in tiles.Children)child.Width=shown.Count==0?width-20:Math.Floor((width-14)/cols)-12;
 }
 void SelectResults(){selected.Clear();selected.UnionWith(shown.Select(i=>i.Id));Refresh();}
 List<Item> Choice()=>items.Where(x=>selected.Contains(x.Id)).ToList();
 void Copy(bool asText){
  var list=Choice();if(list.Count==0)return;
  if(picker){PocketApp.Chosen=list;Close();}else note.Text=Library.Copy(list,asText?"text":"files");
 }
 void Refresh(){
  if(rendering&&Content==null)return;
  shown=Library.Find(search,items.Where(i=>kind=="All"||i.Kind==kind));
  count.Text=shown.Count+" items   /   Newest first";
  tiles.Children.Clear();
  foreach(var item in shown.Take(limit))tiles.Children.Add(Card(item));
  if(shown.Count>limit)tiles.Children.Add(Btn("Load more",()=>{limit+=60;Refresh();}));
  if(shown.Count==0){
   var empty=Stack(false,10,T(items.Count==0?"Ready for your first file":"No matches",20,text,true),Body(items.Count==0?"Pair your phone, then take a photo or add a file.":"Try a different search or category."));
   if(items.Count==0&&!picker)empty.Children.Add(Btn("Pair phone",Pair,true));
   empty.Margin=M(30,75);tiles.Children.Add(empty);
  }
  var choice=Choice();int n=choice.Count;int hidden=n-shown.Count(i=>selected.Contains(i.Id));
  sel.Text=n==0?"No selection":$"{n} selected"+(hidden>0?$" ({hidden} hidden)":"");
  note.Text=n==0?"Click a card to select it":"Only selected items are copied";
  copy.IsEnabled=paths.IsEnabled=n>0;paths.Content=n==1&&choice[0].Kind=="Note"?"Copy text":"Copy paths";
  voice.IsVisible=!picker&&n==1&&choice[0].Kind=="Audio";Fit(tiles.Bounds.Width);
 }
 Control Card(Item item){
  bool active=selected.Contains(item.Id);
  var bg=item.Kind switch{"Audio"=>Color("#EEE7F7","#40364B"),"Video"=>Color("#E4ECF7","#294056"),"File"=>Color("#F1EAE1","#413635"),_=>pale};
  var preview=new Grid{Height=121,ClipToBounds=true};
  string ext=Path.GetExtension(item.Name).TrimStart('.').ToUpperInvariant();
  if(item.Kind=="Audio"){
   var bars=Stack(true,3);bars.HorizontalAlignment=HorizontalAlignment.Center;
   foreach(int h in new[]{5,12,9,21,17,32,23,39,13,19,11,26,8,17,32,46,28,33,18,14,22,11,31,22,15,7})
    bars.Children.Add(new Border{Width=3,Height=h,CornerRadius=new CornerRadius(2),VerticalAlignment=VerticalAlignment.Center,Background=Color("#715894","#CEB7EE")});
   preview.Children.Add(bars);
  }else{
   var tag=T(item.Kind=="Video"?"▶  "+ext:ext,20,text,true);tag.HorizontalAlignment=HorizontalAlignment.Center;preview.Children.Add(tag);
  }
  if(item.Kind=="Photo"){
   try{
    if(!thumbs.TryGetValue(item.Id,out var img)){
     using var fs=File.OpenRead(item.Path);img=Bitmap.DecodeToWidth(fs,480);thumbs[item.Id]=img;
    }
    preview.Children.Add(new Image{Source=img,Stretch=Stretch.UniformToFill});
   }catch{}
  }
  var check=Box(T(active?"✓":"   ",15,active?canvas:text,true),active?accent:white,5);check.HorizontalAlignment=HorizontalAlignment.Right;check.VerticalAlignment=VerticalAlignment.Top;check.Margin=new Thickness(8);
  preview.Children.Add(check);
  var badge=Box(T(item.Kind,11,text,true),white,6);badge.HorizontalAlignment=HorizontalAlignment.Left;badge.VerticalAlignment=VerticalAlignment.Top;badge.Margin=new Thickness(8);preview.Children.Add(badge);
  var art=Box(preview,bg,0);art.ClipToBounds=true;
  var details=Stack(false,4,T(item.Name,14,text,true),T(item.Detail,12,muted));details.Margin=M(6,0,5,5);
  var card=Box(Stack(false,9,art,details),active?pale:white,active?5:6,true);
  card.BorderBrush=active?accent:line;card.BorderThickness=new Thickness(active?2:1);card.Margin=M(0,0,12,13);card.Cursor=new Cursor(StandardCursorType.Hand);
  ToolTip.SetTip(card,item.Name+"\nRight-click to show in Finder");
  card.PointerPressed+=(_,e)=>{
   if(e.GetCurrentPoint(card).Properties.IsRightButtonPressed){Guard(()=>MacTools.OpenFolder(item.Path));return;}
   if(!selected.Remove(item.Id))selected.Add(item.Id);Refresh();
  };
  return card;
 }
 Window Dialog(string name,int width,int height){
  return new Window{Title=name,Width=width,Height=height,CanResize=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=canvas};
 }
 void Popup(Window dialog,Control panel){
  panel.Margin=new Thickness(24);dialog.Content=panel;
  if(validate){dialog.Measure(new Size(dialog.Width,dialog.Height));return;}
  _=dialog.ShowDialog(this);
 }
 public void Settings(){
  var w=Dialog("Preferences",495,420);
  var choose=new ComboBox{ItemsSource=new[]{"System","Light","Dark"},SelectedItem=PocketApp.Choice,Width=154};
  var login=new CheckBox{Content="Open in the menu bar at login",IsChecked=MacTools.AtLogin};
  var feedback=Body("Closing the window keeps transfers running. Use Quit in the menu bar to stop.");
  void Save(){
   try{
    if(login.IsChecked==true||MacTools.AtLogin)MacTools.SetLogin(login.IsChecked==true);
    string value=choose.SelectedItem?.ToString()??"System";File.WriteAllText(PocketApp.Pref,value);
    w.Close();PocketApp.SetTheme(value);
   }catch(Exception e){feedback.Text=e.Message;}
  }
  Popup(w,Stack(false,15,T("Preferences",23,text,true),Ends(T("Appearance",15,text,true),choose),login,feedback,Body(Library.Inbox),Btn("Save",Save,true)));
 }
 void Pair(){
  var ips=validate?new[]{"192.168.1.10"}:Receiver.Addresses();
  if(!validate&&(receiver.State!="Ready"||ips.Length==0)){note.Text=ips.Length==0?"Join the same local network as your phone.":receiver.State;return;}
  var w=Dialog("Phone setup",468,670);
  var ip=new ComboBox{ItemsSource=ips,SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
  var image=new Image{Height=290,Width=290,HorizontalAlignment=HorizontalAlignment.Center};
  var help=Body("");bool install=false,iphone=false;
  void ShowCode(bool first,bool browser=false){
   install=first;iphone=browser;receiver.StopInstall();
   help.Text=browser?"Unencrypted HTTP. Use trusted private Wi-Fi only. Scan with Camera and open Safari. Keep both windows open. QR valid for 10 minutes.":first?"Scan with the regular camera on trusted Wi-Fi. The installer link expires in five minutes or when this page closes.":"Open PromptPocket on Android, tap Pair PC, then scan this private code inside the app.";
   var address=ip.SelectedItem?.ToString()??ips[0];
   using var data=QRCodeGenerator.GenerateQrCode(browser?receiver.IPhone(address):first?receiver.Install(address):receiver.Pair(address),QRCodeGenerator.ECCLevel.M);
   using var png=new PngByteQRCode(data);using var stream=new MemoryStream(png.GetGraphic(10));image.Source=new Bitmap(stream);
  }
  ip.SelectionChanged+=(_,_)=>ShowCode(install,iphone);w.Closed+=(_,_)=>receiver.StopInstall();
  var revoke=Btn("Revoke all phones",()=>{var a=Dialog("Revoke access",420,215);Popup(a,Stack(false,12,Body("All phones will need to scan a new pairing code."),Btn("Confirm revocation",()=>{receiver.Forget();a.Close();ShowCode(false);},true)));});
  ShowCode(false);
  Popup(w,Stack(false,14,T("Connect your phone",24,text,true),Stack(true,10,Btn("Install APK",()=>ShowCode(true)),Btn("Android",()=>ShowCode(false)),Btn("iPhone",()=>ShowCode(false,true))),help,ip,image,revoke));
 }
 void Setup(){
  var w=Dialog("AI setup",545,480);var msg=Body("Connect only apps you trust with your synced files, image previews and clipboard.");
  string path=Environment.ProcessPath!;
  string json=JsonSerializer.Serialize(new{mcpServers=new{promptpocket=new{command=path,args=new[]{"--mcp"}}}},new JsonSerializerOptions{WriteIndented=true});
  string toml="[mcp_servers.promptpocket]\ncommand = "+JsonSerializer.Serialize(path)+"\nargs = [\"--mcp\"]";
  async void Connect(string client){
   msg.Text="Connecting…";
   try{await Task.Run(()=>MacTools.Connect(client));msg.Text="Connected. Restart "+client+".";}catch(Exception e){msg.Text=e.Message;}
  }
  Popup(w,Stack(false,17,T("AI setup",24,text,true),msg,Stack(true,10,Btn("Connect Codex",()=>Connect("Codex"),true),Btn("Connect Claude Code",()=>Connect("Claude Code"),true)),
   Body("For other MCP clients, merge these settings into the client configuration and restart it."),
   Stack(true,8,Btn("Copy MCP JSON",()=>{MacTools.Text(json);msg.Text="Copied MCP settings";}),Btn("Copy Codex TOML",()=>{MacTools.Text(toml);msg.Text="Copied Codex settings";})),
   Box(Body("Try asking your AI tool to inspect the last three photos in PromptPocket or open the picker."),pale)));
 }
 void Transcribe(){
  var i=Choice().Single();var w=Dialog("Voice note",560,490);
  var feedback=Body("Transcribing on this Mac…");
  var language=new ComboBox{ItemsSource=new[]{"Auto detect","English","Urdu"},SelectedIndex=0,Width=133};
  var draft=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=250};
  var run=Btn("Transcribe",()=>{});var clip=Btn("Copy text",()=>{MacTools.Text(draft.Text??"");feedback.Text="Copied";},true);
  async void Start(){
   run.IsEnabled=clip.IsEnabled=false;
   feedback.Text="Transcribing on this Mac…";
   string lang=new[]{"auto","en","ur"}[language.SelectedIndex];
   try{draft.Text=await Task.Run(()=>Speech.Transcribe(i.Path,lang));feedback.Text="Review this draft before copying.";clip.IsEnabled=true;}
   catch(Exception e){feedback.Text=e.GetBaseException().Message;}finally{run.IsEnabled=true;}
  }
  run.Click+=(_,_)=>Start();
  Popup(w,Stack(false,14,T(i.Name,18,text,true),feedback,draft,Ends(Stack(true,8,language,run),clip)));if(!validate)Start();
 }
 public void Validate(){Settings();Setup();Pair();selected.Clear();selected.Add("0");Refresh();Transcribe();}
}
