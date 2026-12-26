using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using static PromptPocket.Design;
namespace PromptPocket;

static partial class Design {
 static readonly Dictionary<string,SolidColorBrush> brushes=new();
 static readonly Dictionary<string,string> night=new(StringComparer.OrdinalIgnoreCase){
  [Ink]="#EFF6F3",[Muted]="#A6BDB6",[Paper]="#101819",[White]="#202C2C",
  [Green]="#79D9C1",[Soft]="#23433F",[Line]="#384A49",
  ["#F1F4EF"]="#162122",["#DCEBE2"]="#20483F",["#F2FAF6"]="#1D3935",["#C4D0C9"]="#63817B",
  ["#E1ECE5"]="#27413B",["#EAE5F4"]="#373043",["#675789"]="#CBB7EF",
  ["#E0EAF4"]="#23354B",["#42648A"]="#ACCDF8",["#F6EAD5"]="#3B3223",["#955C1D"]="#F6C579",
  ["#EFEAE2"]="#3D3531",["#865F42"]="#F1C9AE"
 };
 static bool dark;
 static Color Map(string s)=>(Color)ColorConverter.ConvertFromString(dark?night.GetValueOrDefault(s,s):s);
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 public static void TitleBar(Window w){
  var h=new WindowInteropHelper(w).Handle; if(h==IntPtr.Zero)return;
  int value=dark?1:0;DwmSetWindowAttribute(h,20,ref value,sizeof(int));
 }
 public static void ApplyTheme(string choice){
  bool useDark=choice=="Dark"||(choice=="System"&& (int?)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0);
  if(useDark==dark)return;
  dark=useDark;
  foreach(var entry in brushes.ToArray()){
   if(entry.Value.IsFrozen){brushes.Remove(entry.Key);continue;}
   entry.Value.Color=Map(entry.Key);
  }
  if(Application.Current!=null)foreach(Window window in Application.Current.Windows)TitleBar(window);
 }
}

static class DesktopSettings {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string file=>Path.Combine(Library.Private,"appearance.txt");
 public static string Theme{get;private set;}=File.Exists(file)?File.ReadAllText(file).Trim():"System";
 public static bool AtLogin=>Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue("PromptPocket") is string v&&v.Contains(Environment.ProcessPath!,StringComparison.OrdinalIgnoreCase);
 public static void SetLogin(bool enabled){
  using var reg=Registry.CurrentUser.CreateSubKey(RunKey);
  if(enabled)reg.SetValue("PromptPocket","\""+Environment.ProcessPath+"\" --background");
  else if(AtLogin)reg.DeleteValue("PromptPocket",false);
 }
 public static void Show(Window owner){
  var w=new Window{Title="Preferences",Width=490,Height=405,Owner=owner,Background=B(Paper),WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
  w.SourceInitialized+=(_,_)=>TitleBar(w);
  var title=T("Appearance",21,Ink,true);
  var tabs=Stack(true);
  void ThemeButtons(){
   tabs.Children.Clear();
   foreach(string name in new[]{"System","Light","Dark"}){
    var current=name==Theme;
    tabs.Children.Add(Btn(name,()=>{
     try{File.WriteAllText(file,name);Theme=name;ApplyTheme(Theme);ThemeButtons();}catch(Exception ex){MessageBox.Show(w,ex.Message);}
    },current?Green:White,current?White:Ink,39,current?null:Line).M(0,0,9));
   }
  }
  ThemeButtons();
  var login=new CheckBox{Content=T("Start in the tray when I sign in",15,Ink,true),IsChecked=AtLogin,VerticalContentAlignment=VerticalAlignment.Center};
  login.Click+=(_,_)=>{try{SetLogin(login.IsChecked==true);}catch(Exception ex){login.IsChecked=AtLogin;MessageBox.Show(w,ex.Message);}};
  var location=T(Library.Inbox,13,Green);location.TextWrapping=TextWrapping.Wrap;
  w.Content=Stack(false,title,tabs.M(0,14,0,24),login,T("Minimize or close to hide. Use Quit in the tray to stop.",13,Muted).M(0,9,0,20),
    T("Storage",14,Ink,true),location.M(0,5,0,17),Primary("Done",w.Close)).M(26,12,26,12);
  w.ShowDialog();
 }
}

sealed class PocketTray:IDisposable {
 readonly Forms.NotifyIcon icon;
 readonly DispatcherTimer pulse=new(){Interval=TimeSpan.FromSeconds(3)};
 bool quitting;
 public PocketTray(Application app,Desk window,bool hidden){
  var menu=new Forms.ContextMenuStrip();
  void Restore(){
   window.ShowInTaskbar=true;window.Show();window.WindowState=WindowState.Normal;window.Activate();
  }
  void Hide(){window.Hide();window.ShowInTaskbar=false;}
  void Add(string name,Action fn)=>menu.Items.Add(name,null,(_,_)=>window.Dispatcher.BeginInvoke(fn));
  Add("Open PromptPocket",Restore);
  Add("Open Inbox",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe","\""+Library.Inbox+"\""){UseShellExecute=true}));
  Add("Preferences",()=>{Restore();DesktopSettings.Show(window);});
  menu.Items.Add(new Forms.ToolStripSeparator());
  Add("Quit",()=>{quitting=true;icon!.Visible=false;app.Shutdown();});
  icon=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!),Text="PromptPocket • Local transfer",ContextMenuStrip=menu,Visible=true};
  icon.MouseClick+=(_,e)=>{if(e.Button==Forms.MouseButtons.Left)window.Dispatcher.BeginInvoke(Restore);};
  window.StateChanged+=(_,_)=>{if(window.WindowState==WindowState.Minimized)Hide();};
  window.Closing+=(_,e)=>{if(!quitting){e.Cancel=true;Hide();}};
  app.SessionEnding+=(_,_)=>quitting=true;
  if(hidden){window.ShowInTaskbar=false;window.ShowActivated=false;window.Opacity=0;
   window.Loaded+=(_,_)=>{Hide();window.Opacity=1;};}
  pulse.Tick+=(_,_)=>ApplyTheme(DesktopSettings.Theme);pulse.Start();
 }
 public void Dispose(){pulse.Stop();icon.Visible=false;icon.ContextMenuStrip?.Dispose();icon.Icon?.Dispose();icon.Dispose();}
}
