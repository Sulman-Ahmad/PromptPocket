package local.promptpocket;
import android.content.*;
import android.database.*;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.*;

public class CaptureProvider extends ContentProvider {
 static final String AUTH="local.promptpocket.media";
 static Uri uri(String name){return Uri.parse("content://"+AUTH+"/"+Uri.encode(name));}
 static File file(Context ctx,String name){
  if(name==null||!name.matches("[a-f0-9]{32}\\.(jpg|mp4|m4a|txt)"))throw new IllegalArgumentException("Invalid media ID");
  File dir=new File(ctx.getFilesDir(),"captures");dir.mkdirs();return new File(dir,name);
 }
 public boolean onCreate(){return true;}
 @Override public ParcelFileDescriptor openFile(Uri uri,String mode)throws FileNotFoundException{
   return ParcelFileDescriptor.open(file(getContext(),uri.getLastPathSegment()),ParcelFileDescriptor.parseMode(mode));
 }
 public String getType(Uri uri){
   String s=uri.toString();
   return s.endsWith(".jpg")?"image/jpeg":s.endsWith(".mp4")?"video/mp4":s.endsWith(".txt")?"text/plain":"audio/mp4";
 }
 public Cursor query(Uri u,String[] cols,String selection,String[] args,String sort){
  File f=file(getContext(),u.getLastPathSegment());
  if(cols==null)cols=new String[]{OpenableColumns.DISPLAY_NAME,OpenableColumns.SIZE};
  MatrixCursor c=new MatrixCursor(cols);MatrixCursor.RowBuilder r=c.newRow();
  for(String col:cols)r.add(OpenableColumns.DISPLAY_NAME.equals(col)?f.getName():OpenableColumns.SIZE.equals(col)?Long.valueOf(f.length()):null);
  return c;
 }
 public Uri insert(Uri u,ContentValues v){throw new UnsupportedOperationException();}
 public int delete(Uri u,String s,String[] a){return 0;}
 public int update(Uri u,ContentValues v,String s,String[] a){return 0;}
}
