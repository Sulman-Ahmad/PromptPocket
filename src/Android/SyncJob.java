package local.promptpocket;
import android.app.job.*;
import android.content.*;
import android.net.*;
import android.os.*;
import android.provider.OpenableColumns;
import android.database.Cursor;
import java.io.*;
import java.net.URL;
import java.net.URLEncoder;
import java.security.*;
import java.security.cert.CertificateException;
import java.security.cert.X509Certificate;
import java.util.*;
import java.util.concurrent.*;
import javax.net.ssl.*;
import org.json.*;

public class SyncJob extends JobService {
 static final ExecutorService worker=Executors.newSingleThreadExecutor();
 static final Handler ui=new Handler(Looper.getMainLooper());
 static volatile String status="Ready";
 static volatile Runnable changed;
 static final int JOB=684;
 static SharedPreferences prefs(Context c){return c.getSharedPreferences("pocket",MODE_PRIVATE);}
 static String pair(Context c){return prefs(c).getString("pair","");}
 static String id(){return UUID.randomUUID().toString().replace("-","");}
 static synchronized ArrayList<JSONObject> items(Context c){
  ArrayList<JSONObject> list=new ArrayList<>();
  try{JSONArray a=new JSONArray(prefs(c).getString("list","[]"));for(int i=0;i<a.length();i++)list.add(a.getJSONObject(i));}
  catch(JSONException e){throw new IllegalStateException(e);}
  return list;
 }
 static void save(Context c,ArrayList<JSONObject> list){
  JSONArray a=new JSONArray();for(JSONObject o:list)a.put(o);
  prefs(c).edit().putString("list",a.toString()).apply();notifyUI();
 }
 static synchronized boolean add(Context c,Uri u,String name,String kind,boolean own,long time){
  ArrayList<JSONObject> list=items(c);
  for(JSONObject o:list)if(o.optString("uri").equals(u.toString()))return false;
  try{
   JSONObject o=new JSONObject().put("id",id()).put("uri",u.toString()).put("name",name).put("kind",kind).put("time",time).put("own",own).put("state","Queued");
   list.add(0,o);save(c,list);return true;
  }catch(JSONException e){throw new IllegalStateException(e);}
 }
 static synchronized void update(Context c,String id,String state){
  ArrayList<JSONObject> list=items(c);
  for(JSONObject o:list)if(o.optString("id").equals(id)){
   try{o.put("state",state);}catch(JSONException ignored){}save(c,list);break;
  }
 }
 static synchronized void remove(Context c,JSONObject o){
  ArrayList<JSONObject> list=items(c);String id=o.optString("id");
  list.removeIf(entry->entry.optString("id").equals(id));save(c,list);
  Uri uri=Uri.parse(o.optString("uri"));
  if(o.optBoolean("own"))CaptureProvider.file(c,uri.getLastPathSegment()).delete();
  else try{c.getContentResolver().releasePersistableUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION);}catch(Exception ignored){}
 }
 static boolean queued(Context c){
   for(JSONObject o:items(c))if(!o.optString("state").equals("Sent"))return true;
   return false;
 }
 static void notifyUI(){ui.post(()->{if(changed!=null)changed.run();});}
 static void info(String msg){status=msg;notifyUI();}
 static void schedule(Context c){
   JobScheduler scheduler=c.getSystemService(JobScheduler.class);
   if(pair(c).isEmpty()||!queued(c)){scheduler.cancel(JOB);return;}
   try{
    scheduler.schedule(new JobInfo.Builder(JOB,new ComponentName(c,SyncJob.class))
      .setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY).setPersisted(true).setMinimumLatency(30000)
      .setBackoffCriteria(30000,JobInfo.BACKOFF_POLICY_LINEAR).build());
   }catch(Exception ignored){}
 }
 static void kick(Context c){
   Context ctx=c.getApplicationContext();schedule(ctx);
   if(!pair(ctx).isEmpty())worker.execute(()->{boolean retry=send(ctx);if(!retry && !queued(ctx))ctx.getSystemService(JobScheduler.class).cancel(JOB);});
   else info("Pair to start syncing");
 }
 volatile boolean stopped;
 public boolean onStartJob(JobParameters p){
   stopped=false;worker.execute(()->{boolean retry=send(this);ui.post(()->{if(!stopped)jobFinished(p,retry);});});return true;
 }
 public boolean onStopJob(JobParameters p){stopped=true;return queued(this);}
 static boolean valid(String s){
   if(s==null)return false;
   String[] v=s.split("\\|",-1);
   if(v.length!=5||!v[0].equals("PP1")||!v[2].equals("39417")||!v[3].matches("[0-9A-F]{64}")||!v[4].matches("[0-9A-F]{64}"))return false;
   if(!v[1].matches("(10\\.|192\\.168\\.|172\\.(1[6-9]|2[0-9]|3[01])\\.)[0-9.]+"))return false;
   String[] parts=v[1].split("\\.",-1);if(parts.length!=4)return false;
   for(String a:parts)if(!a.matches("[0-9]{1,3}")||Integer.parseInt(a)>255)return false;
   return true;
 }
 static Network wifi(Context c){
  ConnectivityManager cm=c.getSystemService(ConnectivityManager.class);
  for(Network n:cm.getAllNetworks()){
    NetworkCapabilities caps=cm.getNetworkCapabilities(n);
    if(caps!=null&&caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)&&!caps.hasTransport(NetworkCapabilities.TRANSPORT_VPN))return n;
  }
  return null;
 }
 static String hex(byte[] data){
  StringBuilder b=new StringBuilder();for(byte x:data)b.append(String.format(Locale.US,"%02X",x&255));return b.toString();
 }
 static HttpsURLConnection connect(Network net,String[] v,String path)throws Exception{
  final String pin=v[3];
  X509TrustManager trust=new X509TrustManager(){
   public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}
   public void checkClientTrusted(X509Certificate[] certs,String auth)throws CertificateException{throw new CertificateException();}
   public void checkServerTrusted(X509Certificate[] certs,String auth)throws CertificateException{
    try{
     certs[0].checkValidity();
     if(!pin.equals(hex(MessageDigest.getInstance("SHA-256").digest(certs[0].getEncoded()))))throw new CertificateException("PC changed");
    }catch(Exception e){throw new CertificateException(e);}
   }
  };
  SSLContext ssl=SSLContext.getInstance("TLS");ssl.init(null,new TrustManager[]{trust},null);
  HttpsURLConnection conn=(HttpsURLConnection)net.openConnection(new URL("https://"+v[1]+":"+v[2]+path),java.net.Proxy.NO_PROXY);
  conn.setSSLSocketFactory(ssl.getSocketFactory());
  conn.setHostnameVerifier((host,session)->{
   try{return host.equals(v[1])&&pin.equals(hex(MessageDigest.getInstance("SHA-256").digest(session.getPeerCertificates()[0].getEncoded())));}
   catch(Exception e){return false;}
  });
  conn.setInstanceFollowRedirects(false);conn.setUseCaches(false);conn.setConnectTimeout(5500);conn.setReadTimeout(60000);
  conn.setRequestProperty("Authorization","Bearer "+v[4]);return conn;
 }
 static boolean progress(Context c,String id){
   for(JSONObject o:items(c))if(id.equals(o.optString("id")))return !o.optString("state").equals("Sent");
   return false;
 }
 static long size(Context c,Uri uri){
   try(Cursor cursor=c.getContentResolver().query(uri,new String[]{OpenableColumns.SIZE},null,null,null)){
    if(cursor!=null&&cursor.moveToFirst()&&!cursor.isNull(0))return cursor.getLong(0);
   }catch(Exception ignored){}
   return -1;
 }
 static boolean send(Context c){
  String pair=pair(c);if(!valid(pair)){info("Pair to start syncing");return false;}
  String[] v=pair.split("\\|");Network net=wifi(c);
  if(net==null){info("Waiting for Wi-Fi");return queued(c);}
  try{
   info("Connecting…");HttpsURLConnection ping=connect(net,v,"/ping");
   try{if(ping.getResponseCode()!=200){info("Pair again on this PC");return queued(c);}}finally{ping.disconnect();}
   for(JSONObject o:items(c)){
    String id=o.optString("id");
    if(!progress(c,id)||!pair.equals(pair(c)))continue;
    Uri uri=Uri.parse(o.optString("uri"));long bytes=size(c,uri);
    if(bytes>4294967296L || bytes==0){update(c,id,bytes==0?"Empty file":"Over 4 GB");continue;}
    info("Sending "+o.optString("name"));
    HttpsURLConnection conn=connect(net,v,"/push");
    try{
     conn.setDoOutput(true);conn.setRequestMethod("POST");
     if(bytes>0)conn.setFixedLengthStreamingMode(bytes);else conn.setChunkedStreamingMode(65536);
     conn.setRequestProperty("Content-Type","application/octet-stream");
     conn.setRequestProperty("X-Name",URLEncoder.encode(o.optString("name"),"UTF-8").replace("+","%20"));
     conn.setRequestProperty("X-Time",String.valueOf(o.optLong("time")));conn.setRequestProperty("X-Id",id);
     conn.setRequestProperty("X-Note","Note".equals(o.optString("kind"))?"1":"0");
     try(InputStream in=c.getContentResolver().openInputStream(uri)){
      if(in==null){update(c,id,"Unavailable");continue;}
      try(OutputStream out=new BufferedOutputStream(conn.getOutputStream(),131072)){
       byte[] buf=new byte[131072];int n;long sent=0;int last=0;
       while((n=in.read(buf))!=-1){
        out.write(buf,0,n);sent+=n;
        if(bytes>0&&sent*100/bytes>=last+5){
         if(!pair.equals(pair(c))||!progress(c,id))throw new IOException("Cancelled");
         last=(int)(sent*100/bytes);info("Sending  ·  "+last+"%");
        }
       }
      }
     }
     int code=conn.getResponseCode();update(c,id,code==200?"Sent":code==413?"Over 4 GB":"Retry needed");
    }catch(FileNotFoundException|SecurityException e){update(c,id,"Re-add file");}
    finally{conn.disconnect();}
   }
   info(queued(c)?"Check queued items":"Connected to PC");return queued(c);
  }catch(SSLException e){info("Check PC pairing");return queued(c);}
  catch(Exception e){info("Waiting for your PC");return queued(c);}
 }
}
