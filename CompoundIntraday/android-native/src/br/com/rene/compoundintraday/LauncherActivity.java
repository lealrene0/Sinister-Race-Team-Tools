package br.com.rene.compoundintraday;

import android.app.Activity;
import android.os.Bundle;
import android.os.Build;
import android.content.*;
import android.graphics.Color;
import android.graphics.Typeface;
import android.net.Uri;
import android.widget.*;

/** This activity never creates a WebView; the panel runs in a separate app process. */
public final class LauncherActivity extends Activity {
    private TextView status;
    @Override public void onCreate(Bundle saved){
        super.onCreate(saved);
        ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);scroll.setBackgroundColor(Color.rgb(16,24,25));
        LinearLayout root=new LinearLayout(this);root.setOrientation(LinearLayout.VERTICAL);int p=dp(24);root.setPadding(p,dp(44),p,dp(32));scroll.addView(root);
        TextView eyebrow=text("SEU CAPITAL EM MOVIMENTO",11,Color.rgb(159,175,171));root.addView(eyebrow);
        TextView title=text("compound ↗",34,Color.rgb(209,247,118));title.setTypeface(Typeface.DEFAULT,Typeface.BOLD);title.setPadding(0,dp(12),0,dp(4));root.addView(title);
        root.addView(text("INTRADAY · VERSÃO 2.0",11,Color.rgb(159,175,171)));
        TextView intro=text("Seu diário e sua jornada financeira.",21,Color.WHITE);intro.setPadding(0,dp(40),0,dp(12));root.addView(intro);
        TextView body=text("Abra o painel para registrar pregões, acompanhar compras e explorar os patamares de capital.",15,Color.rgb(190,205,196));body.setLineSpacing(dp(4),1);root.addView(body);
        Button enter=button("Abrir painel",true);enter.setOnClickListener(v->{
            CrashReport.stage(this,"Abrindo painel em processo separado");
            try{Intent intent=new Intent();intent.setClassName(getPackageName(),getPackageName()+".MainActivity");startActivity(intent);}catch(Throwable error){CrashReport.record(this,"Falha ao iniciar Activity do painel",error);refresh();}
        });root.addView(enter);
        Button web=button("Abrir versão web",false);web.setOnClickListener(v->{try{startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse("https://compound-intraday-rene.sprycrab8.chatgpt.site")));}catch(Exception error){Toast.makeText(this,"Nenhum navegador disponível.",Toast.LENGTH_LONG).show();}});root.addView(web);
        status=text("",12,Color.rgb(159,175,171));status.setPadding(0,dp(28),0,dp(10));root.addView(status);
        Button copy=button("Copiar diagnóstico",false);copy.setOnClickListener(v->{ClipboardManager clipboard=(ClipboardManager)getSystemService(CLIPBOARD_SERVICE);clipboard.setPrimaryClip(ClipData.newPlainText("Diagnóstico Compound",CrashReport.report(this)));Toast.makeText(this,"Diagnóstico copiado. Cole na conversa.",Toast.LENGTH_LONG).show();});root.addView(copy);
        root.addView(text("O diagnóstico contém modelo, versão do Android e falha de abertura. Seu histórico financeiro não faz parte do relatório.",11,Color.rgb(159,175,171)));
        setContentView(scroll);refresh();
    }
    @Override protected void onResume(){super.onResume();refresh();}
    private void refresh(){if(status==null)return;String stage=CrashReport.stage(this),error=CrashReport.error(this);status.setText(Build.MODEL+" · Android "+Build.VERSION.RELEASE+"\n"+(error.isEmpty()?(stage.isEmpty()?"Tudo pronto para abrir o painel.":"Última etapa: "+stage):"Foi registrada uma falha ao abrir o painel. Copie o diagnóstico para identificar o motivo."));}
    private int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
    private TextView text(String value,int size,int color){TextView v=new TextView(this);v.setText(value);v.setTextSize(size);v.setTextColor(color);return v;}
    private Button button(String label,boolean primary){Button b=new Button(this);b.setText(label);b.setAllCaps(false);b.setTextSize(15);b.setTextColor(primary?Color.rgb(24,34,18):Color.rgb(237,244,237));b.setBackgroundTintList(android.content.res.ColorStateList.valueOf(primary?Color.rgb(209,247,118):Color.rgb(30,43,43)));LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-1,dp(56));params.topMargin=dp(primary?30:8);b.setLayoutParams(params);return b;}
}
