package local.promptpocket;
import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.graphics.*;
import android.graphics.drawable.*;
import android.media.MediaRecorder;
import android.net.Uri;
import android.os.*;
import android.provider.MediaStore;
import android.provider.OpenableColumns;
import android.text.*;
import android.util.Size;
import android.util.LruCache;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.text.SimpleDateFormat;
import java.util.*;
import java.util.concurrent.*;
import org.json.JSONObject;

@SuppressWarnings("deprecation")
public class Main extends Activity {
 static final int INK=0xff172F30,GREEN=0xff11675C,MUTED=0xff637570,SOFT=0xffE2F0E9,WHITE=0xffFFFFFF,LINE=0xffDDE4DE,PAPER=0xffFBFBF8;
 static final int SCAN=11,PHOTO=12,VIDEO=13,VOICE=14,PICK=15;
 TextView status,device,pair,count,empty;
 ListView list;
 Entries adapter;
 ArrayList<JSONObject> items=new ArrayList<>();
 MediaRecorder recorder;
 File voiceFile;
 AlertDialog recording;
 long started;
 final ExecutorService thumbs=Executors.newFixedThreadPool(2);
 final LruCache<String,Bitmap> cache=new LruCache<>(36);
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 GradientDrawable bg(int c,int radius,boolean line){
  GradientDrawable b=new GradientDrawable();b.setColor(c);b.setCornerRadius(dp(radius));if(line)b.setStroke(dp(1),LINE);return b;
 }
 TextView t(String s,int size,int color,boolean bold){
  TextView v=new TextView(this);v.setText(s);v.setTextColor(color);v.setTextSize(size);v.setGravity(Gravity.CENTER_VERTICAL);v.setTypeface(Typeface.create(bold?"sans-serif-medium":"sans-serif",Typeface.NORMAL));v.setSingleLine();v.setEllipsize(TextUtils.TruncateAt.END);return v;
 }
 TextView pill(String label,int fg,int fill,View.OnClickListener action){
  TextView v=t(label,14,fg,true);v.setBackground(bg(fill,11,fill==WHITE));v.setGravity(Gravity.CENTER);v.setPadding(dp(15),0,dp(15),0);v.setMinHeight(dp(43));v.setOnClickListener(action);return v;
 }
 LinearLayout row(boolean vertical){
  LinearLayout p=new LinearLayout(this);p.setOrientation(vertical?LinearLayout.VERTICAL:LinearLayout.HORIZONTAL);p.setGravity(Gravity.CENTER_VERTICAL);return p;
 }
 LinearLayout.LayoutParams lp(int w,int h,float weight,int left,int top,int right,int bottom){
  LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(w<0?w:dp(w),h<0?h:dp(h),weight);
  p.setMargins(dp(left),dp(top),dp(right),dp(bottom));return p;
 }
 class Glyph extends View{
  String type;int color;
  Glyph(String type,int color){super(Main.this);this.type=type;this.color=color;}
  protected void onDraw(Canvas c){
   super.onDraw(c);Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);p.setColor(color);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.8f);p.setStrokeCap(Paint.Cap.ROUND);p.setStrokeJoin(Paint.Join.ROUND);
   c.scale(getWidth()/24f,getHeight()/24f);
   Path a=new Path();
   switch(type){
    case "Photo":
     a.moveTo(3,7);a.lineTo(7,7);a.lineTo(9,4);a.lineTo(15,4);a.lineTo(17,7);a.lineTo(21,7);a.lineTo(21,20);a.lineTo(3,20);a.close();c.drawPath(a,p);c.drawCircle(12,13,3.6f,p);break;
    case "Video":
     c.drawRoundRect(2,6,15,18,2,2,p);a.moveTo(15,10);a.lineTo(22,6);a.lineTo(22,18);a.lineTo(15,14);c.drawPath(a,p);break;
    case "Audio":
     c.drawRoundRect(9,2,15,15,3,3,p);c.drawArc(5,4,19,19,0,180,false,p);c.drawLine(12,19,12,22,p);break;
    case "Note":
     c.drawLine(6,6,18,6,p);c.drawLine(6,12,18,12,p);c.drawLine(6,18,13,18,p);break;
    case "PC":
     c.drawRoundRect(2,4,22,17,2,2,p);c.drawLine(8,21,16,21,p);c.drawLine(12,17,12,21,p);break;
    default:
     a.moveTo(2,6);a.lineTo(9,6);a.lineTo(11,8);a.lineTo(22,8);a.lineTo(22,20);a.lineTo(2,20);a.close();c.drawPath(a,p);c.drawLine(12,11,12,17,p);c.drawLine(9,14,15,14,p);
   }
  }
 }
 LinearLayout tile(String kind,String label,int action,boolean primary){
  int color=primary?WHITE:GREEN;
  LinearLayout v=row(false);v.setBackground(bg(primary?GREEN:WHITE,15,!primary));
  v.addView(new Glyph(kind,color),lp(23,23,0,15,0,11,0));v.addView(t(label,15,primary?WHITE:INK,true),lp(0,-2,1,0,0,5,0));
  v.setOnClickListener(q->act(action));v.setContentDescription(label);return v;
 }
 public void onCreate(Bundle state){
  super.onCreate(state);
  LinearLayout root=row(true);root.setBackgroundColor(PAPER);root.setGravity(Gravity.TOP);
  root.setOnApplyWindowInsetsListener((v,in)->{
    int top=Build.VERSION.SDK_INT>=35?in.getSystemWindowInsetTop():0;
    int bottom=Build.VERSION.SDK_INT>=35?in.getSystemWindowInsetBottom():0;
    v.setPadding(dp(19),top+dp(14),dp(19),bottom+dp(6));return in;
  });
  LinearLayout header=row(false);
  ImageView logo=new ImageView(this);logo.setImageResource(R.drawable.pocket);header.addView(logo,lp(34,34,0,0,0,10,0));
  header.addView(t("PromptPocket",21,INK,true),lp(0,-2,1,0,0,4,0));
  pair=pill("Pair PC",GREEN,SOFT,v->pairMenu());header.addView(pair);
  root.addView(header,lp(-1,-2,0,0,0,0,19));
  LinearLayout info=row(false);info.setBackground(bg(SOFT,16,false));
  info.addView(new Glyph("PC",GREEN),lp(27,27,0,15,0,13,0));
  LinearLayout labels=row(true);device=t("",15,INK,true);status=t("",13,GREEN,false);labels.addView(device);labels.addView(status,lp(-1,-2,0,0,3,0,0));
  info.addView(labels,lp(0,-2,1,0,0,6,0));info.addView(pill("Sync",GREEN,WHITE,v->SyncJob.kick(this)),lp(-2,42,0,0,0,13,0));
  root.addView(info,lp(-1,78,0,0,0,0,20));
  LinearLayout actions=row(false);actions.addView(t("Add to pocket",19,INK,true),lp(0,-2,1,0,0,0,0));
  actions.addView(pill("+  Note",GREEN,PAPER,v->note()));root.addView(actions);
  LinearLayout a=row(false),b=row(false);
  a.addView(tile("Photo","Photo",PHOTO,true),lp(0,62,1,0,0,5,0));a.addView(tile("Video","Video",VIDEO,false),lp(0,62,1,5,0,0,0));
  b.addView(tile("Audio","Voice note",VOICE,false),lp(0,62,1,0,0,5,0));b.addView(tile("File","Add files",PICK,false),lp(0,62,1,5,0,0,0));
  root.addView(a,lp(-1,-2,0,0,7,0,10));root.addView(b);
  LinearLayout title=row(false);title.addView(t("Recent",19,INK,true),lp(0,-2,1,0,0,0,0));count=t("",13,MUTED,false);title.addView(count);root.addView(title,lp(-1,-2,0,0,25,0,9));
  list=new ListView(this);list.setDivider(null);list.setSelector(new ColorDrawable(Color.TRANSPARENT));list.setVerticalScrollBarEnabled(false);
  list.setOnItemClickListener((p,v,i,id)->details(items.get(i)));adapter=new Entries();list.setAdapter(adapter);
  empty=t("Your pocket is empty.\nTake a photo or add a file to start.",15,MUTED,false);empty.setSingleLine(false);empty.setGravity(Gravity.CENTER);empty.setLineSpacing(dp(5),1);
  root.addView(empty,lp(-1,0,1,0,0,0,0));root.addView(list,lp(-1,0,1,0,0,0,0));list.setEmptyView(empty);
  TextView footer=t("Only items you add here are shared.",12,MUTED,false);footer.setGravity(Gravity.CENTER);
  root.addView(footer,lp(-1,32,0,0,3,0,0));setContentView(root);refresh();
 }
 protected void onResume(){super.onResume();SyncJob.changed=this::refresh;refresh();SyncJob.kick(this);}
 protected void onPause(){SyncJob.changed=null;super.onPause();}
 protected void onStop(){if(recorder!=null){finishVoice(true);if(recording!=null)recording.dismiss();}super.onStop();}
 protected void onDestroy(){thumbs.shutdownNow();super.onDestroy();}
 void refresh(){
  String code=SyncJob.pair(this);boolean paired=SyncJob.valid(code);
  device.setText(paired?"Windows PC  ·  "+code.split("\\|")[1]:"No PC paired");
  pair.setText(paired?"Manage":"Pair PC");status.setText(paired?SyncJob.status:"Scan a code to connect");
  items=SyncJob.items(this);int pending=0;for(JSONObject o:items)if(!"Sent".equals(o.optString("state")))pending++;
  count.setText(pending>0?pending+" pending":items.size()+" items");adapter.notifyDataSetChanged();
 }
 void pairMenu(){
  if(!SyncJob.valid(SyncJob.pair(this))){act(SCAN);return;}
  new AlertDialog.Builder(this).setTitle("Windows PC").setItems(new String[]{"Scan a new PC code","Disconnect","Cancel"},(d,i)->{
   if(i==0)act(SCAN);if(i==1){SyncJob.prefs(this).edit().remove("pair").apply();SyncJob.schedule(this);refresh();}
  }).show();
 }
 void act(int action){
  String permission=action==VOICE?Manifest.permission.RECORD_AUDIO:Manifest.permission.CAMERA;
  if(action!=PICK&&checkSelfPermission(permission)!=PackageManager.PERMISSION_GRANTED){
   requestPermissions(new String[]{permission},action);return;
  }
  try{
   if(action==SCAN)startActivityForResult(new Intent(this,Scanner.class),SCAN);
   else if(action==PICK){
    new AlertDialog.Builder(this).setTitle("Add to pocket").setItems(new String[]{"Gallery photos & videos","Browse files, audio & ZIPs"},(d,i)->selectFiles(i==0)).show();
   }else if(action==VOICE)voice();
   else {
    boolean photo=action==PHOTO;
    String name=SyncJob.id()+(photo?".jpg":".mp4");Uri uri=CaptureProvider.uri(name);
    SyncJob.prefs(this).edit().putString("capture",name).putLong("time",System.currentTimeMillis()).apply();
    Intent capture=new Intent(photo?MediaStore.ACTION_IMAGE_CAPTURE:MediaStore.ACTION_VIDEO_CAPTURE);
    capture.putExtra(MediaStore.EXTRA_OUTPUT,uri);capture.setClipData(ClipData.newRawUri("PromptPocket",uri));
    capture.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_WRITE_URI_PERMISSION);
    startActivityForResult(capture,action);
   }
  }catch(Exception e){msg("Could not open this feature. Check permissions or available apps.");}
 }
 void selectFiles(boolean media){
  if(media&&Build.VERSION.SDK_INT>=33){
   try{
    Intent photos=new Intent(MediaStore.ACTION_PICK_IMAGES);
    photos.putExtra(MediaStore.EXTRA_PICK_IMAGES_MAX,Math.min(MediaStore.getPickImagesMaxLimit(),50));
    startActivityForResult(photos,PICK);return;
   }catch(ActivityNotFoundException ignored){}
  }
  Intent select=new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*");
  if(media)select.putExtra(Intent.EXTRA_MIME_TYPES,new String[]{"image/*","video/*"});
  select.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION);
  select.putExtra(Intent.EXTRA_ALLOW_MULTIPLE,true);
  try{startActivityForResult(select,PICK);}catch(ActivityNotFoundException e){msg("No system document picker available");}
 }
 public void onRequestPermissionsResult(int request,String[] names,int[] grants){
  super.onRequestPermissionsResult(request,names,grants);
  if(grants.length>0&&grants[0]==PackageManager.PERMISSION_GRANTED)act(request);else msg("Permission is needed for this feature only.");
 }
 protected void onActivityResult(int request,int result,Intent data){
  super.onActivityResult(request,result,data);
  if(request==PHOTO||request==VIDEO){
   String file=SyncJob.prefs(this).getString("capture","");if(file.isEmpty())return;
   long time=SyncJob.prefs(this).getLong("time",System.currentTimeMillis());
   SyncJob.prefs(this).edit().remove("capture").apply();
   Uri uri=CaptureProvider.uri(file);revokeUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_WRITE_URI_PERMISSION);
   File f=CaptureProvider.file(this,file);
   if(result==RESULT_OK&&f.length()>0){
    String kind=request==PHOTO?"Photo":"Video";
    SyncJob.add(this,uri,kind+" "+stamp(time)+file.substring(32),kind,true,time);
   }else{f.delete();if(result==RESULT_OK)msg("Camera did not save a file. Use Add files to select it.");}
   return;
  }
  if(result!=RESULT_OK||data==null)return;
  if(request==SCAN){
   String code=data.getStringExtra("code");if(!SyncJob.valid(code))return;
   new AlertDialog.Builder(this).setTitle("Pair with "+code.split("\\|")[1]+"?").setMessage("Pending items and new items you add will sync to this PC over Wi-Fi.").setPositiveButton("Pair",(d,i)->{
    SyncJob.prefs(this).edit().putString("pair",code).apply();refresh();SyncJob.kick(this);
   }).setNegativeButton("Cancel",null).show();
  }else if(request==PICK){
   ArrayList<Uri> selected=new ArrayList<>();
   if(data.getClipData()!=null){ClipData cd=data.getClipData();for(int i=0;i<cd.getItemCount();i++)selected.add(cd.getItemAt(i).getUri());}
   else if(data.getData()!=null)selected.add(data.getData());
   for(Uri u:selected)addRef(u);
  }
 }
 void addRef(Uri uri){
  if(uri==null||!"content".equals(uri.getScheme())||CaptureProvider.AUTH.equals(uri.getAuthority()))return;
  try{
   ContentResolver resolver=getContentResolver();
   resolver.takePersistableUriPermission(uri,Intent.FLAG_GRANT_READ_URI_PERMISSION);
   String name="Selected file";
   try(Cursor cur=resolver.query(uri,new String[]{OpenableColumns.DISPLAY_NAME},null,null,null)){
    if(cur!=null&&cur.moveToFirst()&&!cur.isNull(0))name=cur.getString(0);
   }
   String type=resolver.getType(uri);String kind="File";
   if(type!=null)kind=type.startsWith("image/")?"Photo":type.startsWith("video/")?"Video":type.startsWith("audio/")?"Audio":"File";
   if(!SyncJob.add(this,uri,name,kind,false,System.currentTimeMillis()))msg("Already in your pocket");
  }catch(Exception e){msg("This provider cannot share a lasting link. Try Android Files.");}
 }
 void note(){
  EditText text=new EditText(this);text.setHint("Type or dictate a prompt…");text.setMinLines(4);text.setGravity(Gravity.TOP);text.setFilters(new InputFilter[]{new InputFilter.LengthFilter(12000)});
  int pad=dp(22);text.setPadding(pad,pad,pad,pad);
  new AlertDialog.Builder(this).setTitle("New note").setView(text).setNegativeButton("Cancel",null).setPositiveButton("Save",(d,i)->{
   String body=text.getText().toString().trim();if(body.isEmpty())return;
   String file=SyncJob.id()+".txt";long time=System.currentTimeMillis();
   try(FileOutputStream out=new FileOutputStream(CaptureProvider.file(this,file))){out.write(body.getBytes("UTF-8"));}
   catch(IOException e){msg("Unable to save note");return;}
   SyncJob.add(this,CaptureProvider.uri(file),"Note "+stamp(time)+".txt","Note",true,time);SyncJob.kick(this);
  }).show();
 }
 void voice(){
  try{
   voiceFile=CaptureProvider.file(this,SyncJob.id()+".m4a");recorder=new MediaRecorder();
   recorder.setAudioSource(MediaRecorder.AudioSource.MIC);recorder.setOutputFormat(MediaRecorder.OutputFormat.MPEG_4);recorder.setAudioEncoder(MediaRecorder.AudioEncoder.AAC);
   recorder.setAudioSamplingRate(44100);recorder.setAudioEncodingBitRate(96000);recorder.setOutputFile(voiceFile.getAbsolutePath());recorder.prepare();recorder.start();started=System.currentTimeMillis();
   recording=new AlertDialog.Builder(this).setTitle("Recording voice note").setMessage("00:00").setCancelable(false).setNegativeButton("Discard",(d,i)->finishVoice(false)).setPositiveButton("Save",(d,i)->finishVoice(true)).show();
   SyncJob.ui.post(new Runnable(){public void run(){if(recorder==null)return;long sec=(System.currentTimeMillis()-started)/1000;recording.setMessage(String.format(Locale.US,"%02d:%02d",sec/60,sec%60));SyncJob.ui.postDelayed(this,400);}});
  }catch(Exception e){finishVoice(false);msg("Unable to start recording");}
 }
 void finishVoice(boolean keep){
  if(recorder==null)return;
  try{recorder.stop();}catch(Exception e){if(keep)msg("Recording too short");keep=false;}
  recorder.release();recorder=null;
  if(keep&&voiceFile.length()>0){SyncJob.add(this,CaptureProvider.uri(voiceFile.getName()),"Voice "+stamp(started)+".m4a","Audio",true,started);SyncJob.kick(this);}
  else voiceFile.delete();
 }
 static String stamp(long time){return new SimpleDateFormat("yyyy-MM-dd HH-mm-ss",Locale.US).format(new Date(time));}
 void msg(String s){Toast.makeText(this,s,Toast.LENGTH_LONG).show();}
 void details(JSONObject o){
  boolean own=o.optBoolean("own");Uri u=Uri.parse(o.optString("uri"));
  new AlertDialog.Builder(this).setTitle(o.optString("name")).setMessage(o.optString("state")+"  ·  "+(own?"Saved inside this app":"Linked from storage"))
   .setPositiveButton("Open",(d,i)->{try{
    String mime=getContentResolver().getType(u);
    startActivity(new Intent(Intent.ACTION_VIEW).setDataAndType(u,mime==null?"*/*":mime).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));
   }catch(Exception e){msg("No viewer for this file");}})
   .setNeutralButton("Close",null).setNegativeButton("Remove",(d,i)->{
    new AlertDialog.Builder(this).setTitle("Remove from pocket?").setMessage((own?"This deletes the phone’s in-app original.":"The original stays on your phone.")+" Files already sent to Windows stay there.").setNegativeButton("Cancel",null).setPositiveButton("Remove",(d2,i2)->{SyncJob.remove(this,o);refresh();}).show();
   }).show();
 }
 class Entries extends BaseAdapter{
  public int getCount(){return items.size();}public JSONObject getItem(int i){return items.get(i);}public long getItemId(int i){return i;}
  public View getView(int pos,View old,ViewGroup parent){
   JSONObject o=items.get(pos);String kind=o.optString("kind"),id=o.optString("id"),state=o.optString("state");
   LinearLayout entry=row(false);entry.setPadding(0,dp(7),0,dp(7));
   FrameLayout icon=new FrameLayout(Main.this);boolean audio="Audio".equals(kind);
   icon.setBackground(bg(audio?0xffEAE5F4:SOFT,11,false));icon.setClipToOutline(true);
   icon.addView(new Glyph(kind,audio?0xff675789:GREEN),new FrameLayout.LayoutParams(dp(23),dp(23),Gravity.CENTER));
   if(("Photo".equals(kind)||"Video".equals(kind))&&Build.VERSION.SDK_INT>=29){
    ImageView img=new ImageView(Main.this);img.setScaleType(ImageView.ScaleType.CENTER_CROP);icon.addView(img);
    Bitmap b=cache.get(id);if(b!=null)img.setImageBitmap(b);
    else thumbs.execute(()->{try{
     Bitmap bitmap=getContentResolver().loadThumbnail(Uri.parse(o.optString("uri")),new Size(150,150),null);
     cache.put(id,bitmap);img.post(()->img.setImageBitmap(bitmap));
    }catch(Exception ignored){}});
   }
   entry.addView(icon,lp(51,51,0,0,0,13,0));
   LinearLayout label=row(true);label.addView(t(o.optString("name"),14,INK,true));label.addView(t(new SimpleDateFormat("MMM d  ·  h:mm a",Locale.US).format(new Date(o.optLong("time"))),12,MUTED,false),lp(-1,-2,0,0,4,0,0));
   entry.addView(label,lp(0,-2,1,0,0,8,0));entry.addView(t(state,12,"Sent".equals(state)?GREEN:0xff986321,true));return entry;
  }
 }
}
