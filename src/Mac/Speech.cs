
using Whisper.net;
namespace PromptPocket;
static class Speech {
 public static async Task<string> Transcribe(string path,string language="auto"){
   string model=Path.Combine(Library.AppDir,"ggml-tiny.bin");
   if(!File.Exists(model))throw new Exception("Voice model missing. Keep ggml-tiny.bin beside the Mac app.");
   if(language!="auto"&&language!="ur"&&language!="en")language="auto";
   var temp=Path.Combine(Library.Private,Guid.NewGuid().ToString("N")+".wav");
   try{
   MacTools.Exec("/usr/bin/afconvert",new[]{"-f","WAVE","-d","LEI16@16000","-c","1",path,temp});
   if(new FileInfo(temp).Length>58000000)throw new Exception("Use a voice note shorter than 30 minutes.");
   using var wave=File.OpenRead(temp);
   using var factory=WhisperFactory.FromPath(model);
   var builder=factory.CreateBuilder().WithThreads(Math.Clamp(Environment.ProcessorCount/2,1,4));
   if(language=="auto")builder.WithLanguageDetection();else builder.WithLanguage(language);
   using var processor=builder.Build();
   var output=new StringBuilder();
   await foreach(var segment in processor.ProcessAsync(wave))output.Append(segment.Text.Trim()).Append(' ');
   string transcript=output.ToString().Trim();
   if(string.IsNullOrEmpty(transcript))throw new Exception("No speech detected.");
   return transcript;   } finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static string FromQuery(string query,string lang="auto"){
  var matches=Library.Find(query,Library.All().Where(i=>i.Kind=="Audio"));
  if(matches.Count!=1)throw new Exception("Choose exactly one recording by time, item ID, or 'last 1 audio'.");
  return Task.Run(()=>Transcribe(matches[0].Path,lang)).GetAwaiter().GetResult();
 }
}

