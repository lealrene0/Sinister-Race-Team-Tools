package br.com.rene.compoundintraday;

import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.content.Context;
import android.os.Build;
import android.util.Log;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.util.List;

/** Local startup diagnostics only. Never reads trading history or sends reports. */
public final class CrashReport {
    private CrashReport(){}
    public static void install(Context context){
        final Context app=context.getApplicationContext();
        final Thread.UncaughtExceptionHandler prior=Thread.getDefaultUncaughtExceptionHandler();
        Thread.setDefaultUncaughtExceptionHandler((thread,error)->{
            record(app,"Exceção não tratada na thread "+thread.getName(),error);
            if(prior!=null)prior.uncaughtException(thread,error);
            else{android.os.Process.killProcess(android.os.Process.myPid());System.exit(1);}
        });
    }
    public static void stage(Context c,String text){write(c,"startup-stage.txt",text);}
    public static void record(Context c,String text,Throwable error){write(c,"startup-error.txt",text+"\n"+Log.getStackTraceString(error));}
    public static String stage(Context c){return read(c,"startup-stage.txt");}
    public static String error(Context c){return read(c,"startup-error.txt");}
    private static void write(Context c,String file,String text){try(FileOutputStream out=c.openFileOutput(file,Context.MODE_PRIVATE)){out.write(text.substring(0,Math.min(text.length(),32000)).getBytes(StandardCharsets.UTF_8));}catch(Exception ignored){}}
    private static String read(Context c,String file){try(InputStream in=c.openFileInput(file);ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] buf=new byte[4096];int n;while((n=in.read(buf))!=-1&&out.size()<32000)out.write(buf,0,n);return new String(out.toByteArray(),StandardCharsets.UTF_8);}catch(Exception ignored){return "";}}
    public static String report(Context c){
        StringBuilder s=new StringBuilder("Compound Intraday 2.0 (4)\nAparelho: ").append(Build.MANUFACTURER).append(' ').append(Build.MODEL).append("\nAndroid: ").append(Build.VERSION.RELEASE).append(" / API ").append(Build.VERSION.SDK_INT).append("\nEtapa: ").append(stage(c)).append("\n\n").append(error(c));
        if(Build.VERSION.SDK_INT>=30){
            try{ActivityManager manager=(ActivityManager)c.getSystemService(Context.ACTIVITY_SERVICE);List<ApplicationExitInfo> exits=manager.getHistoricalProcessExitReasons(c.getPackageName(),0,4);
                for(ApplicationExitInfo exit:exits)s.append("\nSaída: processo=").append(exit.getProcessName()).append(" motivo=").append(exit.getReason()).append(" status=").append(exit.getStatus()).append(" descrição=").append(exit.getDescription());
            }catch(Exception error){s.append("\nMotivo de saída indisponível.");}
        }
        return s.toString();
    }
}
