global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Controls.ApplicationLifetimes;
global using Avalonia.Media;
global using Avalonia.Media.Imaging;
global using Avalonia.Layout;
global using Avalonia.Threading;
global using Avalonia.Styling;
using Avalonia.Themes.Fluent;
#if CHECKUI
using Avalonia.Headless;
#endif
namespace PromptPocket;
static partial class Program {
 [STAThread] public static int Main(string[] args){
  try{
#if CHECKUI
   if(args.Contains("--check")){
    AppBuilder.Configure<PocketApp>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).SetupWithoutStarting();
    var window=new MacWindow(false,true);window.Show();
    Dispatcher.UIThread.RunJobs();var bmp=window.CaptureRenderedFrame();bmp!.Save(args[1]);
    window.Validate();Console.WriteLine("Mac UI check passed");return 0;
   }
#endif
   Library.Init();
   if(args.Contains("--mcp")){Mcp();return 0;}
   if(args.Length>0&&args[0] is "list" or "copy" or "paths" or "transcribe"){
    var q=string.Join(" ",args.Skip(1));if(args[0]=="transcribe"){Console.WriteLine(Speech.FromQuery(q));return 0;}
    if(args[0]!="list"&&string.IsNullOrWhiteSpace(q))throw new Exception("Specify a selection");
    var items=Library.Find(q);
    if(args[0]!="list")Library.Copy(items,args[0]=="paths"?"paths":"files");
    Console.WriteLine(JsonSerializer.Serialize(items));return 0;
   }
   PocketApp.Pick=args.Contains("pick");PocketApp.BackgroundStart=args.Contains("--background");
   var result=AppBuilder.Configure<PocketApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
   if(PocketApp.Pick)Console.WriteLine(JsonSerializer.Serialize(PocketApp.Chosen));
   return result;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
public class PocketApp:Application {
 internal static bool Pick,BackgroundStart;
 internal static List<Item> Chosen=new();
 internal static readonly string IconPath=Path.Combine(AppContext.BaseDirectory,"pocket.png");
 internal static string Pref=>Path.Combine(Library.Private,"appearance.txt");
 internal static string Choice="System";
 TrayIcon? icon;
 public override void Initialize(){
  Styles.Add(new FluentTheme());
  if(File.Exists(Pref))Choice=File.ReadAllText(Pref).Trim();
  SetTheme(Choice);
 }
 internal static void SetTheme(string choice){
  Choice=choice;
  Current!.RequestedThemeVariant=choice switch{"Light"=>ThemeVariant.Light,"Dark"=>ThemeVariant.Dark,_=>ThemeVariant.Default};
 }
 public override void OnFrameworkInitializationCompleted(){
  if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life){
   var main=new MacWindow(Pick,false);
   life.MainWindow=main;
   if(!Pick){
    life.ShutdownMode=ShutdownMode.OnExplicitShutdown;
    var menu=new NativeMenu();
    void Add(string name,Action action){var entry=new NativeMenuItem(name);entry.Click+=(_,_)=>action();menu.Items.Add(entry);}
    Add("Open PromptPocket",main.Restore);
    Add("Open Inbox",()=>MacTools.OpenFolder());
    Add("Preferences",()=>{main.Restore();main.Settings();});
    menu.Items.Add(new NativeMenuItemSeparator());
    Add("Quit PromptPocket",()=>{main.AllowClose=true;life.Shutdown();});
    icon=new TrayIcon{Icon=new WindowIcon(IconPath),ToolTipText="PromptPocket",Menu=menu,IsVisible=true};
    TrayIcon.SetIcons(this,new TrayIcons{icon});
    life.Exit+=(_,_)=>icon.Dispose();
    if(BackgroundStart){
     main.Opacity=0;main.ShowActivated=false;
     main.Opened+=(_,_)=>Dispatcher.UIThread.Post(()=>{main.Hide();main.Opacity=1;});
    }
   }
  }
  base.OnFrameworkInitializationCompleted();
 }
}
