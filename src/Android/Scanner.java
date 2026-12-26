package local.promptpocket;
import android.app.*;
import android.content.Intent;
import android.hardware.Camera;
import android.graphics.*;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import com.google.zxing.*;
import com.google.zxing.common.HybridBinarizer;
import com.google.zxing.qrcode.QRCodeReader;
import java.util.*;
import java.util.concurrent.*;

@SuppressWarnings("deprecation")
public class Scanner extends Activity implements SurfaceHolder.Callback,Camera.PreviewCallback {
 Camera camera;
 SurfaceView view;
 TextView hint;
 volatile boolean running,decoding;
 long last;
 final ExecutorService decoder=Executors.newSingleThreadExecutor();
 public void onCreate(Bundle state){
  super.onCreate(state);
  FrameLayout frame=new FrameLayout(this);
  view=new SurfaceView(this);view.getHolder().addCallback(this);
  frame.addView(view);
  hint=new TextView(this);hint.setText("Scan the pairing code on your PC");hint.setTextSize(18);hint.setTextColor(Color.WHITE);
  hint.setGravity(Gravity.CENTER);hint.setPadding(36,100,36,45);hint.setBackgroundColor(0xB018302F);
  frame.addView(hint,new FrameLayout.LayoutParams(-1,-2,Gravity.TOP));
  Button cancel=new Button(this);cancel.setText("Cancel");cancel.setOnClickListener(v->finish());
  FrameLayout.LayoutParams p=new FrameLayout.LayoutParams(-2,-2,Gravity.BOTTOM|Gravity.CENTER_HORIZONTAL);p.bottomMargin=120;frame.addView(cancel,p);setContentView(frame);
 }
 public void surfaceCreated(SurfaceHolder holder){start();}
 public void surfaceChanged(SurfaceHolder holder,int format,int width,int height){}
 public void surfaceDestroyed(SurfaceHolder holder){stop();}
 public void onResume(){super.onResume();if(view.getHolder().getSurface().isValid())start();}
 public void onPause(){stop();super.onPause();}
 public void onDestroy(){decoder.shutdownNow();super.onDestroy();}
 void stop(){
  running=false;if(camera!=null){camera.setPreviewCallback(null);camera.stopPreview();camera.release();camera=null;}
 }
 void start(){
  if(camera!=null)return;
  try{
   camera=Camera.open();Camera.Parameters p=camera.getParameters();
   Camera.Size best=null;
   for(Camera.Size s:p.getSupportedPreviewSizes())if(s.width<=1600&&(best==null||s.width>best.width))best=s;
   if(best!=null)p.setPreviewSize(best.width,best.height);
   if(p.getSupportedFocusModes().contains(Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE))p.setFocusMode(Camera.Parameters.FOCUS_MODE_CONTINUOUS_PICTURE);
   p.setPreviewFormat(ImageFormat.NV21);camera.setParameters(p);
   camera.setDisplayOrientation(90);camera.setPreviewDisplay(view.getHolder());running=true;camera.setPreviewCallback(this);camera.startPreview();
  }catch(Exception e){hint.setText("Camera unavailable. Close other camera apps and try again.");}
 }
 public void onPreviewFrame(byte[] data,Camera cam){
  if(!running||decoding||data==null||System.currentTimeMillis()-last<180)return;
  last=System.currentTimeMillis();decoding=true;
  Camera.Size s=cam.getParameters().getPreviewSize();byte[] gray=Arrays.copyOf(data,s.width*s.height);
  decoder.execute(()->{
   try{
    PlanarYUVLuminanceSource src=new PlanarYUVLuminanceSource(gray,s.width,s.height,0,0,s.width,s.height,false);
    String code=new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(src))).getText();
    runOnUiThread(()->{
     if(!running)return;
     if(!SyncJob.valid(code)){hint.setText("Use the Pair phone code in PromptPocket");return;}
     running=false;setResult(RESULT_OK,new Intent().putExtra("code",code));finish();
    });
   }catch(Exception ignored){}finally{decoding=false;}
  });
 }
}
