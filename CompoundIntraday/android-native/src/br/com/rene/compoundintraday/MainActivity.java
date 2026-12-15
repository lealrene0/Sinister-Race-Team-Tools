package br.com.rene.compoundintraday;

import android.app.Activity;
import android.os.Bundle;
import android.os.Build;
import android.content.Intent;
import android.graphics.Color;
import android.view.View;
import android.view.WindowInsets;
import android.widget.*;
import android.webkit.*;
import android.net.Uri;
import android.util.Log;
import org.json.JSONObject;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.util.*;

/** Native Android shell: no .NET runtime or architecture-specific native libraries. */
public final class MainActivity extends Activity {
    private static final String ORIGIN="https://app.compound.local/";
    private static final int EXPORT=210,IMPORT=211;
    private WebView web;
    private String pendingExport;

    @Override public void onCreate(Bundle saved){
        super.onCreate(saved);
        CrashReport.stage(this,"Activity do painel criada");
        try { startApp(); } catch(Throwable error){ showFailure(error); }
    }
    private void startApp(){
        if(Build.VERSION.SDK_INT<35){getWindow().setStatusBarColor(Color.rgb(16,24,25));getWindow().setNavigationBarColor(Color.rgb(16,24,25));}
        FrameLayout root=new FrameLayout(this);root.setBackgroundColor(Color.rgb(16,24,25));
        CrashReport.stage(this,"Criando o motor WebView");
        web=new WebView(this);web.setBackgroundColor(Color.rgb(16,24,25));
        web.setLayerType(View.LAYER_TYPE_SOFTWARE,null);
        CrashReport.stage(this,"Motor WebView criado; configurando painel");
        WebSettings settings=web.getSettings();settings.setJavaScriptEnabled(true);settings.setDomStorageEnabled(true);
        settings.setAllowFileAccess(false);settings.setAllowContentAccess(false);settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        CookieManager.getInstance().setAcceptThirdPartyCookies(web,false);
        web.addJavascriptInterface(new Bridge(),"Android");
        web.setWebViewClient(new WebViewClient(){
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                Uri uri=request.getUrl();String name=uri.getPath();if(name==null||name.equals("/"))name="/index.html";
                if("app.compound.local".equals(uri.getHost())&&name.matches("/(index\\.html|app-native\\.js|styles\\.css|icon\\.svg|manifest\\.webmanifest)")){
                    try{String type=name.endsWith(".js")?"text/javascript":name.endsWith(".css")?"text/css":name.endsWith(".svg")?"image/svg+xml":name.endsWith(".webmanifest")?"application/manifest+json":"text/html";
                        return new WebResourceResponse(type,"UTF-8",getAssets().open("web"+name));
                    }catch(IOException error){Log.e("CompoundIntraday","Asset indisponível: "+name,error);}
                }
                return new WebResourceResponse("text/plain","UTF-8",404,"Not Found",Collections.emptyMap(),new ByteArrayInputStream(new byte[0]));
            }
            @Override public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest request){
                Uri uri=request.getUrl();if("app.compound.local".equals(uri.getHost()))return false;
                if("https".equals(uri.getScheme()))try{startActivity(new Intent(Intent.ACTION_VIEW,uri));}catch(Exception ignored){}
                return true;
            }
            @Override public void onPageFinished(WebView v,String url){v.evaluateJavascript("var d=document.querySelector('#android-download');if(d)d.remove();",null);}
            @Override public void onReceivedError(WebView v,WebResourceRequest request,WebResourceError error){
                if(request.isForMainFrame())showFailure(new IOException("Falha ao abrir a interface local: "+error.getDescription()));
            }
            @Override public boolean onRenderProcessGone(WebView v,RenderProcessGoneDetail detail){
                CrashReport.record(MainActivity.this,"Motor de renderização encerrado",new IOException(detail.didCrash()?"O processo WebView falhou.":"O sistema encerrou o processo WebView."));
                try{android.view.ViewParent parent=v.getParent();if(parent instanceof android.view.ViewGroup)((android.view.ViewGroup)parent).removeView(v);v.destroy();}catch(Throwable ignored){}
                web=null;finish();return true;
            }
        });
        web.setWebChromeClient(new WebChromeClient(){@Override public boolean onConsoleMessage(ConsoleMessage m){Log.d("CompoundIntraday",m.message()+" ("+m.lineNumber()+")");return true;}});
        root.addView(web,new FrameLayout.LayoutParams(-1,-1));
        root.setOnApplyWindowInsetsListener((v,insets)->{
            if(Build.VERSION.SDK_INT>=30){android.graphics.Insets i=insets.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime());v.setPadding(i.left,i.top,i.right,i.bottom);}
            else v.setPadding(insets.getSystemWindowInsetLeft(),insets.getSystemWindowInsetTop(),insets.getSystemWindowInsetRight(),insets.getSystemWindowInsetBottom());
            return insets;
        });
        setContentView(root);CrashReport.stage(this,"Carregando a interface local");web.loadUrl(ORIGIN+"index.html");
    }
    private void showFailure(Throwable error){
        Log.e("CompoundIntraday","Falha de inicialização",error);
        CrashReport.record(this,"Falha de inicialização do painel",error);
        runOnUiThread(()->{LinearLayout panel=new LinearLayout(this);panel.setOrientation(LinearLayout.VERTICAL);panel.setPadding(32,64,32,32);panel.setBackgroundColor(Color.rgb(16,24,25));
            TextView text=new TextView(this);text.setTextColor(Color.WHITE);text.setTextSize(18);text.setText("Compound Intraday\n\nNão foi possível abrir a interface.\n\n"+error.getClass().getSimpleName()+": "+error.getMessage()+"\n\nVerifique se o Android System WebView está atualizado.");text.setTextIsSelectable(true);panel.addView(text);
            Button retry=new Button(this);retry.setText("Tentar novamente");retry.setOnClickListener(v->{try{startApp();}catch(Throwable e){showFailure(e);}});panel.addView(retry);
            Button copy=new Button(this);copy.setText("Copiar diagnóstico");copy.setOnClickListener(v->{android.content.ClipboardManager clipboard=(android.content.ClipboardManager)getSystemService(CLIPBOARD_SERVICE);clipboard.setPrimaryClip(android.content.ClipData.newPlainText("Diagnóstico Compound",CrashReport.report(this)));notifyUser("Diagnóstico copiado. Cole na conversa.");});panel.addView(copy);
            Button browser=new Button(this);browser.setText("Abrir versão web");browser.setOnClickListener(v->{try{startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse("https://compound-intraday-rene.sprycrab8.chatgpt.site")));}catch(Exception ignored){}});panel.addView(browser);setContentView(panel);});
    }
    public final class Bridge {
        @JavascriptInterface public void ready(){CrashReport.stage(MainActivity.this,"Painel carregado com sucesso");}
        @JavascriptInterface public void exportFile(String name,String mime,String content){runOnUiThread(()->{
            if(pendingExport!=null){notifyUser("Conclua ou cancele o salvamento anterior.");return;}
            if(content.length()>5000000){notifyUser("Arquivo muito grande.");return;}
            pendingExport=content;Intent intent=new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("text/csv".equals(mime)?"text/csv":"application/json");
            intent.putExtra(Intent.EXTRA_TITLE,"compound-intraday-historico.csv".equals(name)?name:"compound-intraday-backup.json");
            try{startActivityForResult(intent,EXPORT);}catch(Exception e){pendingExport=null;notifyUser("Não foi possível abrir o seletor de arquivos.");}
        });}
        @JavascriptInterface public void importFile(){runOnUiThread(()->{try{startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*"),IMPORT);}catch(Exception e){notifyUser("Não foi possível abrir o seletor de arquivos.");}});}
        @JavascriptInterface public void minimize(){runOnUiThread(()->moveTaskToBack(true));}
    }
    private void notifyUser(String message){Toast.makeText(this,message,Toast.LENGTH_LONG).show();}
    @Override protected void onActivityResult(int code,int result,Intent data){
        super.onActivityResult(code,result,data);
        if(code==EXPORT){String content=pendingExport;pendingExport=null;if(result!=RESULT_OK||data==null||data.getData()==null||content==null)return;
            try(OutputStream output=getContentResolver().openOutputStream(data.getData(),"wt")){if(output==null)throw new IOException();output.write(content.getBytes(StandardCharsets.UTF_8));notifyUser("Arquivo salvo no local escolhido.");}catch(Exception e){notifyUser("Não foi possível salvar o arquivo.");}}
        if(code==IMPORT&&result==RESULT_OK&&data!=null&&data.getData()!=null){
            try(InputStream input=getContentResolver().openInputStream(data.getData());Reader reader=new InputStreamReader(input,StandardCharsets.UTF_8)){StringBuilder text=new StringBuilder();char[] buffer=new char[8192];int count;while((count=reader.read(buffer))!=-1){text.append(buffer,0,count);if(text.length()>5000000)throw new IOException();}web.evaluateJavascript("window.compoundImport("+JSONObject.quote(text.toString())+")",null);}catch(Exception e){notifyUser("Não foi possível ler o JSON. Máximo de 5 MB.");}}
    }
    @Override public void onBackPressed(){if(web!=null)web.evaluateJavascript("(function(){var d=document.querySelector('dialog[open]');if(d){d.close();return;}if(location.hash&&location.hash!=='#dashboard'){location.hash='dashboard';}else{Android.minimize();}})()",null);else moveTaskToBack(true);}
}
