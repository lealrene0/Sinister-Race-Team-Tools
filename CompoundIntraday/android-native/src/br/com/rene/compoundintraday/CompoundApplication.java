package br.com.rene.compoundintraday;
import android.app.Application;
public final class CompoundApplication extends Application {
    @Override public void onCreate(){super.onCreate();CrashReport.install(this);}
}
