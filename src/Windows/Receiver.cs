using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Server.Kestrel.Core;
namespace PromptPocket;
class Receiver {
 public const int Port=39417;
 public const long Limit=4L*1024*1024*1024;
 public event Action? Received;
 public string State="Starting";
 public string Fingerprint="";
 string key="";
 WebApplication? app;
 readonly SemaphoreSlim gate=new(2);
 readonly HashSet<string> busy=new();
 static string ProtectedPath(string name)=>Path.Combine(Library.Private,name+".bin");
 static byte[] ReadOrMake(string name,Func<byte[]> create){
  var f=ProtectedPath(name);
#if WINDOWS
  if(File.Exists(f))return ProtectedData.Unprotect(File.ReadAllBytes(f),null,DataProtectionScope.CurrentUser);
  var data=create(); File.WriteAllBytes(f,ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser));return data;
#else
  if(File.Exists(f))return File.ReadAllBytes(f);
  var data=create();
  using var stream=new FileStream(f,new FileStreamOptions{Access=FileAccess.Write,Mode=FileMode.CreateNew,UnixCreateMode=UnixFileMode.UserRead|UnixFileMode.UserWrite});
  stream.Write(data);return data;
#endif
 }
 static byte[] MakeCert(){
  using var rsa=RSA.Create(2048);
  var req=new CertificateRequest("CN=PromptPocket",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
  using var cert=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddYears(5));
  return cert.Export(X509ContentType.Pfx);
 }
 public string Pair(string ip)=>$"PP1|{ip}|{Port}|{Fingerprint}|{key}";
 public void Forget(){StopInstall();File.Delete(ProtectedPath("token"));key=Convert.ToHexString(ReadOrMake("token",()=>RandomNumberGenerator.GetBytes(32)));}
 static bool Local(IPAddress? ip){
  if(ip==null)return false;
  if(ip.IsIPv4MappedToIPv6)ip=ip.MapToIPv4();
  if(IPAddress.IsLoopback(ip))return true;
  var b=ip.GetAddressBytes();
  return b.Length==4 && (b[0]==10 || (b[0]==192 && b[1]==168) || (b[0]==172 && b[1]>=16 && b[1]<=31));
 }
 public static string[] Addresses()=>NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up)
 .OrderByDescending(i=>i.GetIPProperties().GatewayAddresses.Count>0).ThenByDescending(i=>i.NetworkInterfaceType==NetworkInterfaceType.Wireless80211)
 .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(u=>u.Address).Where(a=>a.AddressFamily==AddressFamily.InterNetwork && Local(a)&&!IPAddress.IsLoopback(a)).Select(a=>a.ToString()).Distinct().ToArray();
 public string Apk=>Path.Combine(Library.AppDir,"PromptPocket.apk");
 string ticket="";
 DateTime expires;
 public string Install(string ip){
  StopInstall();
  ticket="/"+Convert.ToHexString(RandomNumberGenerator.GetBytes(18))+"/PromptPocket.apk";
  expires=DateTime.UtcNow.AddMinutes(5);
  return $"http://{ip}:{Port+1}{ticket}";
 }
 public void StopInstall(){ticket="";safari=null;}
 sealed class SafariSession(string address){
  public readonly string Host=address;
  public readonly string Token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
  public readonly DateTime Until=DateTime.UtcNow.AddMinutes(10);
  public long Remaining=1024L*1024*1024;
  public int Slots=100;
 }
 volatile SafariSession? safari;
 public string IPhone(string ip){
  StopInstall();
  var s=new SafariSession($"{ip}:{Port+1}");
  safari=s;
  return $"http://{s.Host}/iphone#{s.Token}";
 }
 static async Task<bool> AllowSafari(HttpContext ctx,SafariSession? s){
  var r=ctx.Request;var res=ctx.Response;
  if(s==null || s.Until<=DateTime.UtcNow || r.Host.Value!=s.Host)return false;
  res.Headers["Cache-Control"]="no-store";
  res.Headers["X-Content-Type-Options"]="nosniff";
  res.Headers["Referrer-Policy"]="no-referrer";
  res.Headers["Content-Security-Policy"]="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
  if(r.Method=="GET" && r.Path=="/iphone"){
   using var page=typeof(Receiver).Assembly.GetManifestResourceStream("PromptPocket.iPhone.html")!;
   res.StatusCode=200;res.ContentType="text/html; charset=utf-8";await page.CopyToAsync(res.Body);
   return false;
  }
  if(r.Method!="POST" || r.Path!="/iphone/upload")return false;
  if(r.Headers.Origin.ToString()!="http://"+s.Host ||
    !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(s.Token),Encoding.ASCII.GetBytes(r.Headers["X-Pocket-Session"].ToString()))){
   res.StatusCode=403;return false;
  }
  lock(s){
   if(r.ContentLength is not long length || length<=0 || length>s.Remaining || s.Slots==0){res.StatusCode=413;return false;}
   s.Remaining-=length;s.Slots--;
  }
  return true;
 }
 public async Task Start(){
  try{
   key=Convert.ToHexString(ReadOrMake("token",()=>RandomNumberGenerator.GetBytes(32)));
   var cert=X509CertificateLoader.LoadPkcs12(ReadOrMake("identity",MakeCert),null,X509KeyStorageFlags.UserKeySet);
   Fingerprint=Convert.ToHexString(cert.GetCertHash(HashAlgorithmName.SHA256));
   var b=WebApplication.CreateSlimBuilder(new WebApplicationOptions{ContentRootPath=Library.Root,Args=[]});
   b.Logging.ClearProviders();
   b.WebHost.ConfigureKestrel(k=>{
    k.Limits.MaxRequestBodySize=Limit;k.Limits.MaxConcurrentConnections=12;k.AddServerHeader=false;
    k.Listen(IPAddress.Any,Port,o=>{o.Protocols=HttpProtocols.Http1;o.UseHttps(cert);});
    k.Listen(IPAddress.Any,Port+1,o=>o.Protocols=HttpProtocols.Http1);
   });
   app=b.Build();
   app.Run(Handle);
   await app.StartAsync(); State="Ready";
  }catch(Exception e){State="Offline • "+e.GetBaseException().Message;}
 }
 public async Task Stop(){if(app!=null)await app.StopAsync();}
 async Task Handle(HttpContext ctx){
  var r=ctx.Request;var res=ctx.Response;
  res.StatusCode=404;
  if(!Local(ctx.Connection.RemoteIpAddress))return;
  if(!r.IsHttps){
   if(ticket!="" && r.Path.Value==ticket && r.Method=="GET" && DateTime.UtcNow<expires && File.Exists(Apk)){
    res.StatusCode=200;res.ContentType="application/vnd.android.package-archive";res.ContentLength=new FileInfo(Apk).Length;
    res.Headers.ContentDisposition="attachment; filename=\"PromptPocket.apk\"";await res.SendFileAsync(Apk);return;
   }
  }
  var session=r.IsHttps?null:safari;
  if(!r.IsHttps){
   if(!await AllowSafari(ctx,session))return;
  }else{
   if(!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes("Bearer "+key),Encoding.ASCII.GetBytes(r.Headers.Authorization.ToString()))){res.StatusCode=401;return;}
   if(r.Path=="/ping"){res.StatusCode=200;await res.WriteAsync("PP1");return;}
   if(r.Path!="/push"||r.Method!="POST")return;
  }
  var id=r.Headers["X-Id"].ToString();
  if(id.Length!=32 || !Guid.TryParseExact(id,"N",out _) || r.ContentLength>Limit){res.StatusCode=400;return;}
  string meta=Path.Combine(Library.Index,id+".json");
  if(File.Exists(meta)){res.StatusCode=200;return;}
  if(!await gate.WaitAsync(0)){res.StatusCode=429;return;}
  lock(busy)if(!busy.Add(id)){gate.Release();res.StatusCode=409;return;}
  string temp=Path.Combine(Library.Private,id+".part");
  try{
   string name=Library.Safe(Uri.UnescapeDataString(r.Headers["X-Name"].ToString()));
   if(!long.TryParse(r.Headers["X-Time"],out var when))when=0;
   var now=DateTimeOffset.UtcNow;
   var date=(when>946684800000 && when<=now.ToUnixTimeMilliseconds()+300000 ? DateTimeOffset.FromUnixTimeMilliseconds(when):now).UtcDateTime;
   string folder=Path.Combine(Library.Inbox,date.ToLocalTime().ToString("yyyy-MM-dd"));
   Directory.CreateDirectory(folder);
   string dest=Path.Combine(folder,date.ToLocalTime().ToString("HHmmss")+"_"+id[..8]+"_"+name);
   long size=0;
   await using(var fs=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None,131072,true)){
    byte[] buf=new byte[131072];int read;
    while((read=await r.Body.ReadAsync(buf,ctx.RequestAborted))>0){
     if(session!=null && session!=safari){res.StatusCode=403;return;}
     size+=read;if(size>Limit){res.StatusCode=413;return;}
     await fs.WriteAsync(buf.AsMemory(0,read),ctx.RequestAborted);
    }
   }
   if(size==0){res.StatusCode=400;return;}
   if(session!=null && session!=safari){res.StatusCode=403;return;}
   var kind=Library.KindOf(name);
   if(r.Headers["X-Note"]=="1" && name.EndsWith(".txt") && size<=65536)kind="Note";
   var item=new Item(id,name,dest,kind,date,size);
   await File.WriteAllTextAsync(meta+".tmp",JsonSerializer.Serialize(item,new JsonSerializerOptions{IgnoreReadOnlyProperties=true}));
   File.Move(temp,dest,true);File.Move(meta+".tmp",meta,true);
   res.StatusCode=200;Received?.Invoke();
  }catch{res.StatusCode=500;}
  finally{lock(busy)busy.Remove(id);gate.Release();try{File.Delete(temp);}catch{}}
 }
}

