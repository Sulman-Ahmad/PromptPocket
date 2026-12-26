using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Linq;
using System.Reflection;

class Installer : Form {
 const string app="PromptPocket";
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string uninstall=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PromptPocket";
 static string here=AppDomain.CurrentDomain.BaseDirectory;
 static string payload=Path.Combine(here,"Desktop.zip");
 static string expected="__HASH__";
 static string prefix="App-1.0";
 static string PathExe(string folder){return Path.Combine(folder,prefix,"PromptPocket.exe");}
 static string startMenu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"PromptPocket.lnk");
 static string desktop=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"PromptPocket.lnk");
 static bool night=(int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0;
 static Color fg=ColorTranslator.FromHtml(night?"#EBF6F2":"#152F30"),bg=ColorTranslator.FromHtml(night?"#162122":"#FBFBF8");
 TextBox path=new TextBox();
 CheckBox login=new CheckBox(),link=new CheckBox();
 Label info=new Label();
 Button install;
 bool done=false;
 static string Q(string s){return "\""+s+"\"";}
 static void Shortcut(string dest,string target,bool remove){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic file=shell.CreateShortcut(dest);
  if(remove){if(File.Exists(dest)&&string.Equals((string)file.TargetPath,target,StringComparison.OrdinalIgnoreCase))File.Delete(dest);return;}
  file.TargetPath=target;file.WorkingDirectory=Path.GetDirectoryName(target);file.IconLocation=target+",0";file.Save();
 }
 static void Register(string root,bool onLogin,bool onDesktop){
  string exe=PathExe(root);
  File.Copy(Application.ExecutablePath,Path.Combine(root,"Uninstall.exe"),true);
  using(var key=Registry.CurrentUser.CreateSubKey(run)){
    if(onLogin)key.SetValue(app,Q(exe)+" --background");
    else if(Convert.ToString(key.GetValue(app)).StartsWith(Q(exe)))key.DeleteValue(app,false);
  }
  using(var key=Registry.CurrentUser.CreateSubKey(uninstall)){
    key.SetValue("DisplayName",app);key.SetValue("DisplayVersion","1.1");key.SetValue("InstallLocation",root);
    key.SetValue("DisplayIcon",exe);key.SetValue("UninstallString",Q(Path.Combine(root,"Uninstall.exe"))+" --remove");
  }
  Shortcut(startMenu,exe,false);
  if(onDesktop)Shortcut(desktop,exe,false);
 }
 static void Remove(){
  string root=here.TrimEnd('\\');string exe=PathExe(root);
  if(!File.Exists(Path.Combine(root,prefix,"installed.flag")))throw new Exception("Unable to locate this installation.");
  if(MessageBox.Show("Quit PromptPocket in the tray and close connected AI tools first. Remove the desktop app and shortcuts? Your Inbox and pairing data will stay in place.",app,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  var files=Manifest();
  if(files.Any(p=>Locked(Path.Combine(root,prefix,p))))throw new Exception("Close PromptPocket and connected tools, then retry.");
  Shortcut(startMenu,exe,true);Shortcut(desktop,exe,true);
  using(var key=Registry.CurrentUser.CreateSubKey(run))if(Convert.ToString(key.GetValue(app)).StartsWith(Q(exe)))key.DeleteValue(app,false);
  using(var key=Registry.CurrentUser.OpenSubKey(uninstall)){
   if(key!=null && string.Equals(Convert.ToString(key.GetValue("InstallLocation")),root,StringComparison.OrdinalIgnoreCase))Registry.CurrentUser.DeleteSubKey(uninstall,false);
  }
  foreach(string line in files)File.Delete(Path.Combine(root,prefix,line));
  foreach(string dir in files.Select(s=>Path.GetDirectoryName(Path.Combine(root,prefix,s))).Distinct().OrderByDescending(p=>p.Length)){
   if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
  }
  MessageBox.Show("App files removed. The Inbox, settings and this uninstaller are still in "+root+".",app);
 }
 static bool Locked(string f){
  if(!File.Exists(f))return false;
  try{using(File.Open(f,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}return false;}catch{return true;}
 }
 static string[] Manifest(){
  using(var read=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("files.txt")))
   return read.ReadToEnd().Split(new char[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
 }
 static void Extract(string root){
  if(!File.Exists(payload))throw new Exception("Extract the entire ZIP first. Keep Setup and Desktop.zip together.");
  string dest=Path.Combine(root,prefix);
  if(Directory.Exists(dest)&&!File.Exists(Path.Combine(dest,"installed.flag"))&&Directory.EnumerateFileSystemEntries(dest).Any())throw new Exception("Choose an empty installation folder.");
  if(Directory.Exists(dest)&&(File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0)throw new Exception("Choose a regular folder.");
  var list=Manifest();
  using(var input=File.OpenRead(payload)){
   using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")!=expected)throw new Exception("Package check failed. Please extract a fresh copy.");
   input.Position=0;
   using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
    if(list.Length!=zip.Entries.Count)throw new Exception("Incomplete package.");
    if(list.Any(p=>Locked(Path.Combine(dest,p))))throw new Exception("Quit PromptPocket and connected AI tools before upgrading.");
    Directory.CreateDirectory(root);
    string stage=Path.Combine(root,".setup-"+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(stage);
    foreach(var entry in zip.Entries){
     if(!list.Contains(entry.FullName))throw new Exception("Unexpected package entry.");
     string file=Path.Combine(stage,entry.FullName);
     Directory.CreateDirectory(Path.GetDirectoryName(file));entry.ExtractToFile(file);
    }
    if(!Directory.Exists(dest))Directory.Move(stage,dest);
    else{
     foreach(var p in list){
      var to=Path.Combine(dest,p);Directory.CreateDirectory(Path.GetDirectoryName(to));
      File.Copy(Path.Combine(stage,p),to,true);File.Delete(Path.Combine(stage,p));
     }
     foreach(var folder in Directory.GetDirectories(stage,"*",SearchOption.AllDirectories).OrderByDescending(p=>p.Length))Directory.Delete(folder);
     Directory.Delete(stage);
    }
   }
  }
 }
 T Add<T>(T c,string s,int x,int y,int w,int h) where T:Control {
  c.Text=s;c.SetBounds(x,y,w,h);c.ForeColor=fg;Controls.Add(c);return c;
 }
 Button Btn(string text,int x,int y,int w){
  var b=Add(new Button(),text,x,y,w,40);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=ColorTranslator.FromHtml("#11675C");b.ForeColor=Color.White;b.Cursor=Cursors.Hand;return b;
 }
 public Installer(){
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Text="Install PromptPocket";StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;
  Font=new Font("Segoe UI",10f);BackColor=bg;ClientSize=new Size(558,410);
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Add(new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},"",30,29,43,43);
  Add(new Label(),"PromptPocket",85,25,340,45).Font=new Font("Segoe UI",21f,FontStyle.Bold);
  Add(new Label(),"Windows desktop   /   1.1",32,87,420,27);
  Add(new Label(),"App, offline voice model and Inbox",32,130,465,25).Font=new Font("Segoe UI",10f,FontStyle.Bold);
  string def=Directory.Exists(@"D:\")?@"D:\PromptPocket\Desktop":Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PromptPocket");
  Add(path,def,32,165,380,32);path.BackColor=night?Color.FromArgb(35,53,53):Color.White;
  Btn("Browse",427,157,99).Click+=delegate{
   using(var dlg=new FolderBrowserDialog{Description="Choose a folder for the app and its Inbox"})if(dlg.ShowDialog()==DialogResult.OK)path.Text=Path.Combine(dlg.SelectedPath,app);
  };
  Add(login,"Start in the system tray when I sign in",32,216,493,27).Checked=true;
  Add(link,"Create a desktop shortcut",32,248,493,27).Checked=true;
  Add(info,"No administrator account or separate runtime required.",32,293,495,50);
  install=Btn("Install",391,348,135);install.Click+=Begin;
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(!install.Enabled)e.Cancel=true;};
 }
 async void Begin(object sender,EventArgs args){
  if(done){Process.Start(PathExe(path.Text));Close();return;}
  try{
   if(!Path.IsPathRooted(path.Text)||path.Text.StartsWith(@"\\"))throw new Exception("Choose a local drive.");
   var root=Path.GetFullPath(path.Text).TrimEnd('\\');
   if(root.Length<4)throw new Exception("Choose a folder inside the drive.");
   path.Text=root;foreach(Control child in Controls)child.Enabled=false;
   info.Enabled=true;info.Text="Checking and installing the desktop app…";
   await Task.Run(()=>Extract(root));
   Register(root,login.Checked,link.Checked);done=true;install.Text="Open app";info.Text="Installed. Open the app and choose Pair phone to connect Android or iPhone.";
  }catch(Exception e){MessageBox.Show(e.Message,app);info.Text="Installation could not finish. Check the folder and retry.";foreach(Control c in Controls)c.Enabled=true;}
  finally{install.Enabled=true;}
 }
 [STAThread]static int Main(string[] args){
  try{
   if(args.Length==2&&args[0]=="--verify-extract"){if(Directory.Exists(args[1]))return 2;Extract(Path.GetFullPath(args[1]));return 0;}
   Application.EnableVisualStyles();
   if(args.Contains("--remove")||Path.GetFileName(Application.ExecutablePath).Equals("Uninstall.exe",StringComparison.OrdinalIgnoreCase))Remove();
   else Application.Run(new Installer());return 0;
  }catch(Exception e){if(args.Contains("--verify-extract"))Console.Error.WriteLine(e.ToString());else MessageBox.Show(e.Message,app);return 1;}
 }
}
