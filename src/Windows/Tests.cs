using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
namespace PromptPocket;
static class Tests{
 public static async Task<int> Bridge(){
  var receiver=new Receiver();
  await receiver.Start();if(receiver.State!="Ready")throw new Exception(receiver.State);
  using var data=QRCoder.QRCodeGenerator.GenerateQrCode(receiver.Pair("192.168.1.120"),QRCoder.QRCodeGenerator.ECCLevel.M);
  using var qr=new QRCoder.PngByteQRCode(data);
  string path=Path.Combine(Library.Root,"bridge.png");File.WriteAllBytes(path,qr.GetGraphic(8));
  Console.WriteLine("ready");Console.ReadLine();File.Delete(path);await receiver.Stop();return 0;
 }
 public static async Task<int> Run(){
  var receiver=new Receiver();
  await receiver.Start();if(receiver.State!="Ready")throw new Exception(receiver.State);
  using var client=new HttpClient(new HttpClientHandler{UseProxy=false,ServerCertificateCustomValidationCallback=(_,cert,_,_)=>cert?.GetCertHashString(HashAlgorithmName.SHA256)==receiver.Fingerprint}){BaseAddress=new Uri("https://127.0.0.1:"+Receiver.Port)};
  void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK  "+msg);}
  try{
   Check((await client.GetAsync("/ping")).StatusCode==HttpStatusCode.Unauthorized,"reject unpaired request");
   client.DefaultRequestHeaders.Add("Authorization","Bearer "+receiver.Pair("127.0.0.1").Split('|')[4]);
   Check(await client.GetStringAsync("/ping")=="PP1","pinned TLS and pairing");
   var id=Guid.NewGuid().ToString("N");client.DefaultRequestHeaders.Add("X-Id",id);
   client.DefaultRequestHeaders.Add("X-Name",Uri.EscapeDataString("../desk photo.jpg"));
   byte[] payload=RandomNumberGenerator.GetBytes(500007);
   Check((await client.PostAsync("/push",new ByteArrayContent(payload))).IsSuccessStatusCode,"transfer");
   var item=Library.Find(id).Single();
   Check(File.ReadAllBytes(item.Path).SequenceEqual(payload)&&Path.GetFullPath(item.Path).StartsWith(Library.Inbox),"exact content and safe filename");
   Check((await client.PostAsync("/push",new ByteArrayContent(payload))).IsSuccessStatusCode&&Library.Find(id).Count==1,"duplicate id");
   Check(Library.Find("last 1 photos").First().Id==id,"last photo query");
   receiver.Forget();
   Check((await client.GetAsync("/ping")).StatusCode==HttpStatusCode.Unauthorized,"revoke pairing");
   var link=new Uri(receiver.IPhone("127.0.0.1"));
   using var safari=new HttpClient(new HttpClientHandler{UseProxy=false}){BaseAddress=link};
   Check((await safari.GetStringAsync("/iphone")).Contains("Send to desktop"),"iPhone sender page");
   var noteId=Guid.NewGuid().ToString("N");
   safari.DefaultRequestHeaders.Add("X-Id",noteId);
   safari.DefaultRequestHeaders.Add("X-Name","Prompt.txt");
   safari.DefaultRequestHeaders.Add("X-Note","1");
   async Task<HttpStatusCode> Send()=> (await safari.PostAsync("/iphone/upload",new StringContent("Test note"))).StatusCode;
   Check(await Send()==HttpStatusCode.Forbidden,"reject missing Safari credentials");
   safari.DefaultRequestHeaders.Add("X-Pocket-Session",link.Fragment[1..]);
   Check(await Send()==HttpStatusCode.Forbidden,"reject missing origin");
   safari.DefaultRequestHeaders.Add("Origin",link.GetLeftPart(UriPartial.Authority));
   var status=await Send();
   Check(status==HttpStatusCode.OK,"Safari upload "+status);
   var note=Library.Find(noteId).Single();
   Check(note.Kind=="Note"&&note.Description=="Test note","Safari note in Inbox");
   Check(await Send()==HttpStatusCode.OK&&Library.Find(noteId).Count==1,"retry without duplicate");
   receiver.IPhone("127.0.0.1");
   Check(await Send()==HttpStatusCode.Forbidden,"reject replaced session");
   receiver.StopInstall();
   Check(await Send()==HttpStatusCode.NotFound,"reject closed session");
   File.Delete(note.Path);File.Delete(Path.Combine(Library.Index,noteId+".json"));
   File.Delete(item.Path);File.Delete(Path.Combine(Library.Index,id+".json"));
  }finally{await receiver.Stop();}
  return 0;
 }
}
