using NAudio.Wave;
using Whisper.net;
namespace PromptPocket;
static class Speech {
 public static async Task<string> Transcribe(string path,string language="auto"){
   string model=Path.Combine(Library.AppDir,"ggml-tiny.bin");
   if(!File.Exists(model))throw new Exception("Voice model missing. Keep ggml-tiny.bin beside the Windows app.");
   if(language!="auto"&&language!="ur"&&language!="en")language="auto";
   using var audio=new MediaFoundationReader(path);
   if(audio.TotalTime.TotalMinutes>30)throw new Exception("Use a voice note shorter than 30 minutes.");
   using var convert=new MediaFoundationResampler(audio,new WaveFormat(16000,16,1)){ResamplerQuality=48};
   using var wave=new MemoryStream();
   var buf=new byte[32000];
   using(var writer=new WaveFileWriter(new NAudio.Utils.IgnoreDisposeStream(wave),convert.WaveFormat)){
    int n;while((n=convert.Read(buf,0,buf.Length))>0){
     writer.Write(buf,0,n);
     if(wave.Length>58000000)throw new Exception("Recording too long");
    }
   }
   wave.Position=0;
   using var factory=WhisperFactory.FromPath(model);
   var builder=factory.CreateBuilder().WithThreads(Math.Clamp(Environment.ProcessorCount/2,1,4));
   if(language=="auto")builder.WithLanguageDetection();else builder.WithLanguage(language);
   using var processor=builder.Build();
   var output=new StringBuilder();
   await foreach(var segment in processor.ProcessAsync(wave))output.Append(segment.Text.Trim()).Append(' ');
   string transcript=output.ToString().Trim();
   if(string.IsNullOrEmpty(transcript))throw new Exception("No speech detected.");
   return transcript;
 }
 public static string FromQuery(string query,string lang="auto"){
  var matches=Library.Find(query,Library.All().Where(i=>i.Kind=="Audio"));
  if(matches.Count!=1)throw new Exception("Choose exactly one recording by time, item ID, or 'last 1 audio'.");
  return Task.Run(()=>Transcribe(matches[0].Path,lang)).GetAwaiter().GetResult();
 }
 public static void Test(string wav){
  string dest=Path.ChangeExtension(wav,"m4a");
  using(var reader=new WaveFileReader(wav))MediaFoundationEncoder.EncodeToAac(reader,dest,96000);
  Console.WriteLine(Task.Run(()=>Transcribe(dest)).GetAwaiter().GetResult());
 }
}
