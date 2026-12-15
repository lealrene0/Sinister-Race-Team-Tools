package com.mobiledesk.remote;

import android.app.Activity;
import android.app.AlertDialog;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowManager;
import android.view.inputmethod.InputMethodManager;
import android.widget.Button;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.HorizontalScrollView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import org.json.JSONArray;
import org.json.JSONObject;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.LinkedHashSet;
import java.util.Set;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * MobileDesk Android — UI 100% nativa em Views/Java, sem WebView.
 * Não usa serviços de terceiros: só o servidor local do Windows na porta 8765.
 */
public final class MainActivity extends Activity {
    private static final int BG = Color.rgb(11,17,28);
    private static final int PANEL = Color.rgb(22,32,49);
    private static final int BUTTON = Color.rgb(38,51,70);
    private static final int ACCENT = Color.rgb(52,158,239);
    private static final int TEXT = Color.rgb(233,241,251);
    private static final int MUTED = Color.rgb(161,179,201);
    private static final int DANGER = Color.rgb(177,63,71);

    private final ExecutorService requests = Executors.newSingleThreadExecutor();
    private final Handler handler = new Handler(Looper.getMainLooper());
    private SharedPreferences prefs;
    private LinearLayout root, page;
    private TextView status;
    private String ip = "", token = "", pcName = "PC";
    private final Set<String> activeMods = new LinkedHashSet<>();
    private boolean manualLeftHold = false, dragLeftHold = false, twoFinger = false, twoFingerMoved = false, pointerMoved = false;
    private float lastX, lastY, downX, downY, secondY;
    private long downAt, lastMoveAt;
    private Runnable longPressAction;
    private int selectedTab = 0;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().setStatusBarColor(BG);
        getWindow().setNavigationBarColor(BG);
        getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
        prefs = getSharedPreferences("mobiledesk", MODE_PRIVATE);
        ip = prefs.getString("ip", "");
        token = prefs.getString("token", "");
        if (!ip.isEmpty() && !token.isEmpty()) {
            createShell();
            verifyConnection();
        } else showConnect();
    }

    private int dp(int value) { return Math.round(value * getResources().getDisplayMetrics().density); }
    private GradientDrawable rounded(int color, int radius) {
        GradientDrawable background = new GradientDrawable();
        background.setColor(color);
        background.setCornerRadius(dp(radius));
        return background;
    }
    private LinearLayout vertical() {
        LinearLayout layout = new LinearLayout(this);
        layout.setOrientation(LinearLayout.VERTICAL);
        return layout;
    }
    private LinearLayout horizontal() {
        LinearLayout layout = new LinearLayout(this);
        layout.setOrientation(LinearLayout.HORIZONTAL);
        layout.setGravity(Gravity.CENTER_VERTICAL);
        return layout;
    }
    private void pad(View view, int x, int y) { view.setPadding(dp(x),dp(y),dp(x),dp(y)); }
    private TextView text(String value, int size, int color, boolean bold) {
        TextView view = new TextView(this);
        view.setText(value);
        view.setTextSize(size);
        view.setTextColor(color);
        view.setGravity(Gravity.CENTER_VERTICAL);
        if (bold) view.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
        return view;
    }
    private Button button(String label, int backgroundColor, Runnable action) {
        Button b = new Button(this);
        b.setAllCaps(false);
        b.setText(label);
        b.setTextSize(13);
        b.setTextColor(TEXT);
        b.setBackground(rounded(backgroundColor, 12));
        b.setMinHeight(0);
        b.setMinimumHeight(0);
        b.setPadding(dp(8),dp(10),dp(8),dp(10));
        b.setOnClickListener(v -> action.run());
        return b;
    }
    private void addButton(LinearLayout dest, String label, int color, Runnable action) {
        Button b = button(label,color,action);
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(-1,dp(52));
        params.bottomMargin=dp(8);
        dest.addView(b,params);
    }
    private void gap(LinearLayout parent, int height) {
        View spacer = new View(this);
        parent.addView(spacer, new LinearLayout.LayoutParams(1,dp(height)));
    }
    private void heading(String heading, String note) {
        TextView title = text(heading,23,TEXT,true);
        page.addView(title);
        if (note != null) {
            TextView subtitle = text(note,13,MUTED,false);
            subtitle.setPadding(0,dp(4),0,dp(12));
            page.addView(subtitle);
        }
    }
    private void section(String label) {
        gap(page,12);
        TextView t=text(label,16,TEXT,true);
        t.setPadding(0,0,0,dp(8));
        page.addView(t);
    }
    private EditText edit(String hint, int inputType) {
        EditText e = new EditText(this);
        e.setSingleLine(true);
        e.setInputType(inputType);
        e.setTextColor(TEXT);
        e.setHintTextColor(MUTED);
        e.setHint(hint);
        e.setBackground(rounded(PANEL,12));
        e.setPadding(dp(15),dp(12),dp(15),dp(12));
        return e;
    }
    private void toast(String msg) { runOnUiThread(() -> Toast.makeText(this,msg,Toast.LENGTH_LONG).show()); }

    private boolean validPrivateIP(String s) {
        String[] p=s.trim().split("\\.");
        if(p.length!=4) return false;
        int[] n=new int[4];
        try { for(int i=0;i<4;i++){ n[i]=Integer.parseInt(p[i]); if(n[i]<0||n[i]>255)return false;} }
        catch(NumberFormatException e){return false;}
        return n[0]==10 || n[0]==192&&n[1]==168 || n[0]==172&&n[1]>=16&&n[1]<=31 || n[0]==169&&n[1]==254;
    }
    private void showConnect() {
        root=vertical();root.setBackgroundColor(BG);pad(root,20,24);setContentView(root);
        root.addView(text("MobileDesk",30,TEXT,true));
        gap(root,10);
        root.addView(text("Controle seu Windows 11 pelo Android, sem mensalidade e na sua rede Wi-Fi.",15,MUTED,false));
        gap(root,24);
        TextView h=text("Conectar ao computador",18,TEXT,true);root.addView(h);
        gap(root,10);
        EditText ipField=edit("IP local do PC • ex.: 192.168.1.12",android.text.InputType.TYPE_CLASS_PHONE);
        ipField.setText(ip); root.addView(ipField,new LinearLayout.LayoutParams(-1,dp(58)));
        gap(root,10);
        EditText pinField=edit("PIN de 6 dígitos",android.text.InputType.TYPE_CLASS_NUMBER);
        pinField.setFilters(new android.text.InputFilter[]{new android.text.InputFilter.LengthFilter(6)});
        root.addView(pinField,new LinearLayout.LayoutParams(-1,dp(58)));
        gap(root,18);
        addButton(root,"Conectar ao Windows",ACCENT,() -> {
            String candidate=ipField.getText().toString().trim();
            String pin=pinField.getText().toString().trim();
            if(!validPrivateIP(candidate)) {toast("Use o IP privado exibido pelo MobileDesk no Windows");return;}
            if(!pin.matches("[0-9]{6}")) {toast("Digite o PIN de seis números");return;}
            ip=candidate;token="";
            JSONObject q=new JSONObject();
            try{q.put("pin",pin);}catch(Exception ignored){}
            requests.execute(() -> {
                try {
                    JSONObject response = call("/api/pair",q,false);
                    token=response.getString("token");
                    pcName=response.optString("pc","PC");
                    prefs.edit().putString("ip",ip).putString("token",token).apply();
                    runOnUiThread(() -> { createShell();hideKeyboard(ipField); });
                }catch(Exception e){toast("Falha ao parear: "+e.getMessage());}
            });
        });
        gap(root,14);
        root.addView(text("No PC: clique duas vezes no ícone do MobileDesk ao lado do relógio. Ele mostra o IP e o PIN. Use apenas Wi-Fi privado de confiança.",13,MUTED,false));
    }
    private void hideKeyboard(View v) {
        InputMethodManager m=(InputMethodManager)getSystemService(INPUT_METHOD_SERVICE);
        if(m!=null)m.hideSoftInputFromWindow(v.getWindowToken(),0);
    }
    private JSONObject call(String path, JSONObject payload, boolean authorize) throws Exception {
        HttpURLConnection c=null;
        try {
            c=(HttpURLConnection)new URL("http://"+ip+":8765"+path).openConnection();
            c.setConnectTimeout(3500);c.setReadTimeout(6500);
            c.setRequestProperty("Accept","application/json");
            if(authorize)c.setRequestProperty("X-MobileDesk-Token",token);
            if(payload!=null) {
                c.setRequestMethod("POST");c.setDoOutput(true);
                c.setRequestProperty("Content-Type","application/json");
                byte[] bytes=payload.toString().getBytes(StandardCharsets.UTF_8);
                try(OutputStream out=c.getOutputStream()){out.write(bytes);}
            }
            InputStream in=c.getResponseCode()<400?c.getInputStream():c.getErrorStream();
            if(in==null)throw new Exception("Nenhuma resposta do PC");
            ByteArrayOutputStream buffer=new ByteArrayOutputStream();
            try(InputStream stream=in){byte[] bytes=new byte[4096];int count;
                while((count=stream.read(bytes))!=-1){buffer.write(bytes,0,count);if(buffer.size()>100000)throw new Exception("Resposta grande demais");}
            }
            JSONObject data=new JSONObject(buffer.toString("UTF-8"));
            if(c.getResponseCode()>=400)throw new Exception(data.optString("error","Erro HTTP "+c.getResponseCode()));
            return data;
        }finally{if(c!=null)c.disconnect();}
    }
    private void verifyConnection(){
        requests.execute(() -> {
            try {
                JSONObject response=call("/api/status",null,true);
                pcName=response.optString("pc","PC");
                runOnUiThread(() -> {if(status!=null) status.setText("● "+pcName);});
            }catch(Exception e){toast("Servidor indisponível. Verifique o Wi-Fi e o PC.");}
        });
    }
    private void sendInput(JSONObject payload) {
        // Serial worker guarantees key-down/up and drag ordering.
        requests.execute(() -> {
            try {call("/api/input",payload,true);}
            catch(Exception e){toast(e.getMessage());}
        });
    }
    private JSONObject request(String type, String action){
        JSONObject obj=new JSONObject();
        try{obj.put("type",type);if(action!=null)obj.put("action",action);}catch(Exception ignored){}
        return obj;
    }
    private void sendKey(String name,String action) {
        JSONObject obj=request("key",action);
        try{obj.put("key",name);}catch(Exception ignored){}
        sendInput(obj);
    }
    private void sendCombo(String...keys){
        JSONObject obj=request("combo",null);
        try{obj.put("keys",new JSONArray(keys));}catch(Exception ignored){}
        sendInput(obj);
    }
    private void sendButton(String which,String action){
        JSONObject obj=request("button",action);
        try{obj.put("button",which);}catch(Exception ignored){}
        sendInput(obj);
    }
    private void sendMove(int dx,int dy){
        if(dx==0&&dy==0)return;
        JSONObject obj=request("move",null);
        try{obj.put("dx",Math.max(-250,Math.min(250,dx)));obj.put("dy",Math.max(-250,Math.min(250,dy)));}catch(Exception ignored){}
        sendInput(obj);
    }
    private void wheel(int amount){
        JSONObject obj=request("wheel",null);
        try{obj.put("delta",amount);}catch(Exception ignored){}
        sendInput(obj);
    }
    private void system(String action, String confirm){
        JSONObject obj=request("system",action);
        if(confirm!=null)try{obj.put("confirm",confirm);}catch(Exception ignored){}
        sendInput(obj);
    }
    private void sendText(String action,String content){
        if(content.isEmpty()){toast("Digite ou cole algum texto primeiro");return;}
        JSONObject obj=request(action,null);
        try{obj.put("text",content);}catch(Exception ignored){}
        sendInput(obj);
    }
    private void createShell() {
        root=vertical();root.setBackgroundColor(BG);setContentView(root);
        LinearLayout top=horizontal();pad(top,16,12);top.setBackgroundColor(PANEL);
        LinearLayout names=vertical();names.addView(text("MobileDesk",21,TEXT,true));
        status=text("● "+pcName,11,MUTED,false);names.addView(status);
        top.addView(names,new LinearLayout.LayoutParams(0,-2,1f));
        Button refresh=button("↻",BUTTON,this::verifyConnection);
        top.addView(refresh,new LinearLayout.LayoutParams(dp(48),dp(42)));
        root.addView(top);
        HorizontalScrollView navScroll=new HorizontalScrollView(this);navScroll.setHorizontalScrollBarEnabled(false);
        LinearLayout nav=horizontal();nav.setPadding(dp(6),dp(7),dp(6),dp(7));
        String[] namesTabs={"Mouse","Teclado","F1–F12","Texto","PC"};
        for(int i=0;i<namesTabs.length;i++) {
            final int index=i;
            Button b=button(namesTabs[i],i==selectedTab?ACCENT:BUTTON,() -> {
                releaseKeys();releaseMouse();selectedTab=index;createShell();
            });
            LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(dp(102),dp(43));p.leftMargin=dp(4);nav.addView(b,p);
        }
        navScroll.addView(nav);root.addView(navScroll);
        ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);
        page=vertical();pad(page,16,12);
        scroll.addView(page,new ScrollView.LayoutParams(-1,-2));
        root.addView(scroll,new LinearLayout.LayoutParams(-1,0,1f));
        switch(selectedTab) {
            case 0: mousePage();break;
            case 1: keyboardPage();break;
            case 2: functionPage();break;
            case 3: clipboardPage();break;
            default: systemPage();
        }
    }
    private void mousePage() {
        heading("Touchpad","1 dedo: mover e tocar • segurar e arrastar • 2 dedos: scroll/toque direito");
        FrameLayout touchpad = new FrameLayout(this);
        touchpad.setBackground(rounded(PANEL,22));
        TextView center = text("✦\n\nÁREA DE TOQUE\n\nMova o dedo para controlar o cursor",18,MUTED,true);
        center.setGravity(Gravity.CENTER);
        center.setClickable(false);
        touchpad.addView(center,new FrameLayout.LayoutParams(-1,-1));
        touchpad.setOnTouchListener((view,event)-> touch(event));
        page.addView(touchpad,new LinearLayout.LayoutParams(-1,dp(305)));
        gap(page,10);
        rowButtons(page,new String[]{"Esquerdo","Direito"},new Runnable[]{()->sendButton("left","click"),()->sendButton("right","click")});
        rowButtons(page,new String[]{"Scroll ↑","Scroll ↓","Clique do meio"},new Runnable[]{()->wheel(3),()->wheel(-3),()->sendButton("middle","click")});
        rowButtons(page,new String[]{"Duplo clique","Segurar / soltar"},new Runnable[]{()->sendButton("left","double"),()->{
            manualLeftHold=!manualLeftHold;sendButton("left",manualLeftHold?"down":"up");
            toast(manualLeftHold?"Botão esquerdo pressionado: arraste no touchpad":"Botão esquerdo solto");
        }});
    }
    private boolean touch(MotionEvent e) {
        int action=e.getActionMasked();
        if(action==MotionEvent.ACTION_DOWN) {
            twoFinger=false;twoFingerMoved=false;pointerMoved=false;
            downX=lastX=e.getX();downY=lastY=e.getY();downAt=System.currentTimeMillis();lastMoveAt=0;
            if(longPressAction!=null)handler.removeCallbacks(longPressAction);
            longPressAction=() -> {
                if(!pointerMoved&&!twoFinger&&!manualLeftHold) {dragLeftHold=true;sendButton("left","down");toast("Arraste para mover ou selecionar");}
            };
            handler.postDelayed(longPressAction,420);
            return true;
        }
        if(action==MotionEvent.ACTION_POINTER_DOWN) {
            if(longPressAction!=null)handler.removeCallbacks(longPressAction);
            if(dragLeftHold) {dragLeftHold=false;sendButton("left","up");}
            twoFinger=true;secondY=(e.getY(0)+e.getY(1))/2f;
            return true;
        }
        if(action==MotionEvent.ACTION_MOVE) {
            if(e.getPointerCount()>=2) {
                float y=(e.getY(0)+e.getY(1))/2f;
                float dy=y-secondY;
                if(Math.abs(dy)>dp(12)){wheel(dy<0?2:-2);secondY=y;twoFingerMoved=true;}
            } else if(!twoFinger) {
                float x=e.getX(),y=e.getY();
                if(Math.abs(x-downX)+Math.abs(y-downY)>dp(10)){
                    pointerMoved=true;
                    if(longPressAction!=null)handler.removeCallbacks(longPressAction);
                }
                long now=System.currentTimeMillis();
                if(now-lastMoveAt>=22){
                    float sensitivity=1.3f;
                    sendMove(Math.round((x-lastX)*sensitivity),Math.round((y-lastY)*sensitivity));
                    lastX=x;lastY=y;lastMoveAt=now;
                }
            }
            return true;
        }
        if(action==MotionEvent.ACTION_UP || action==MotionEvent.ACTION_CANCEL) {
            if(longPressAction!=null)handler.removeCallbacks(longPressAction);
            if(dragLeftHold){dragLeftHold=false;sendButton("left","up");}
            else if(action==MotionEvent.ACTION_UP && twoFinger && !twoFingerMoved)sendButton("right","click");
            else if(action==MotionEvent.ACTION_UP && !pointerMoved && !twoFinger && !manualLeftHold && System.currentTimeMillis()-downAt<450)sendButton("left","click");
            twoFinger=false;return true;
        }
        return true;
    }
    private void rowButtons(LinearLayout parent,String[] labels,Runnable[] actions) {
        LinearLayout row=horizontal();
        for(int i=0;i<labels.length;i++){
            Button b=button(labels[i],BUTTON,actions[i]);
            LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,dp(52),1f);
            p.leftMargin=i==0?0:dp(5);row.addView(b,p);
        }
        parent.addView(row);
        gap(parent,8);
    }
    private void keyRow(String[][] keys) {
        HorizontalScrollView scroller=new HorizontalScrollView(this);
        scroller.setHorizontalScrollBarEnabled(false);
        LinearLayout line=horizontal();
        for(String[] k:keys){
            Button b=button(k[0],BUTTON,()->{});
            String code=k[1];
            // Touch actions produce distinct physical down/up events; enables held keys for games.
            b.setOnTouchListener((view,event)-> {
                int act=event.getActionMasked();
                if(act==MotionEvent.ACTION_DOWN){b.setBackground(rounded(ACCENT,12));sendKey(code,"down");return true;}
                if(act==MotionEvent.ACTION_UP || act==MotionEvent.ACTION_CANCEL){b.setBackground(rounded(BUTTON,12));sendKey(code,"up");return true;}
                return true;
            });
            LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(dp(code.equals("SPACE")?172:52),dp(51));
            p.rightMargin=dp(5);line.addView(b,p);
        }
        scroller.addView(line);page.addView(scroller);gap(page,8);
    }
    private void keyboardPage() {
        heading("Teclado completo","Pressione, segure e solte teclas. Os modificadores ficam ativos até tocar novamente.");
        rowButtons(page,new String[]{"Ctrl","Alt","Shift","Win"},new Runnable[]{()->modifier("CTRL"),()->modifier("ALT"),()->modifier("SHIFT"),()->modifier("WIN")});
        keyRow(new String[][]{{"Esc","ESC"},{"1","1"},{"2","2"},{"3","3"},{"4","4"},{"5","5"},{"6","6"},{"7","7"},{"8","8"},{"9","9"},{"0","0"},{"-","MINUS"},{"=","EQUAL"},{"⌫","BACKSPACE"}});
        keyRow(new String[][]{{"Tab","TAB"},{"Q","Q"},{"W","W"},{"E","E"},{"R","R"},{"T","T"},{"Y","Y"},{"U","U"},{"I","I"},{"O","O"},{"P","P"},{"[","BRACKETLEFT"},{"]","BRACKETRIGHT"},{"\\","BACKSLASH"}});
        keyRow(new String[][]{{"Caps","CAPSLOCK"},{"A","A"},{"S","S"},{"D","D"},{"F","F"},{"G","G"},{"H","H"},{"J","J"},{"K","K"},{"L","L"},{";","SEMICOLON"},{"'","QUOTE"},{"Enter","ENTER"}});
        keyRow(new String[][]{{"`~","GRAVE"},{"Z","Z"},{"X","X"},{"C","C"},{"V","V"},{"B","B"},{"N","N"},{"M","M"},{",","COMMA"},{".","PERIOD"},{"/","SLASH"},{"Espaço","SPACE"}});
        section("Navegação");
        keyRow(new String[][]{{"←","LEFT"},{"↑","UP"},{"↓","DOWN"},{"→","RIGHT"},{"Home","HOME"},{"End","END"},{"PgUp","PAGEUP"},{"PgDn","PAGEDOWN"},{"Ins","INSERT"},{"Del","DELETE"}});
        section("Teclado numérico");
        keyRow(new String[][]{{"Num","NUMLOCK"},{"7","NUM7"},{"8","NUM8"},{"9","NUM9"},{"/","NUMDIVIDE"},{"*","NUMMULTIPLY"},{"-","NUMSUBTRACT"}});
        keyRow(new String[][]{{"4","NUM4"},{"5","NUM5"},{"6","NUM6"},{"+","NUMADD"},{"1","NUM1"},{"2","NUM2"},{"3","NUM3"},{"0","NUM0"},{".","NUMDECIMAL"},{"Enter","NUMENTER"}});
        page.addView(text("Para chat com acentos, use a aba Texto. Consoles de jogos podem exigir teclado físico ou layout específico.",13,MUTED,false));
    }
    private void modifier(String name){
        boolean active=activeMods.contains(name);
        if(active){activeMods.remove(name);sendKey(name,"up");}else{activeMods.add(name);sendKey(name,"down");}
        toast(name+(active?" solto":" pressionado"));
    }
    private void keyGrid(String[][] items,int perRow,boolean combos) {
        for(int i=0;i<items.length;i+=perRow) {
            LinearLayout row=horizontal();
            for(int j=i;j<Math.min(items.length,i+perRow);j++) {
                final String[] pair=items[j];
                Button b=button(pair[0],BUTTON,()->{
                    if(combos)sendCombo(pair[1].split(",")); else {sendKey(pair[1],"press");}
                });
                LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,dp(54),1f);p.rightMargin=dp(6);
                row.addView(b,p);
            }
            page.addView(row);gap(page,8);
        }
    }
    private void functionPage(){
        heading("Funções e atalhos","Teclas F1 a F12 e combinações rápidas do Windows.");
        String[][] f=new String[12][2];
        for(int i=0;i<12;i++){f[i][0]="F"+(i+1);f[i][1]=f[i][0];}
        keyGrid(f,4,false);
        section("Atalhos");
        keyGrid(new String[][]{
            {"Copiar","CTRL,C"},{"Colar","CTRL,V"},
            {"Recortar","CTRL,X"},{"Selecionar tudo","CTRL,A"},
            {"Desfazer","CTRL,Z"},{"Gerenciador","CTRL,SHIFT,ESC"},
            {"Alt + Tab","ALT,TAB"},{"Alt + F4","ALT,F4"},
            {"Executar","WIN,R"},{"Explorador","WIN,E"},
            {"Área de trabalho","WIN,D"},{"Bloquear","WIN,L"}
        },2,true);
        section("Jogos e console");
        keyGrid(new String[][]{{"` / ~","GRAVE"},{"Esc","ESC"},{"Enter","ENTER"},{"Tab","TAB"},{"Space","SPACE"},{"Print Screen","PRINTSCREEN"}},2,false);
        page.addView(text("Ctrl+Alt+Del real não pode ser emitido por um programa comum. Jogos com anticheat ou Raw Input podem bloquear comandos simulados.",13,MUTED,false));
    }
    private void clipboardPage(){
        heading("Texto & clipboard","Cole no Android e envie para o campo ativo no Windows, com acentos e Unicode.");
        final EditText box=edit("Cole ou digite aqui",android.text.InputType.TYPE_CLASS_TEXT|android.text.InputType.TYPE_TEXT_FLAG_MULTI_LINE);
        box.setSingleLine(false);box.setGravity(Gravity.TOP);
        box.setMinLines(6);box.setMaxLines(12);
        page.addView(box,new LinearLayout.LayoutParams(-1,dp(180)));
        gap(page,12);
        addButton(page,"Usar texto copiado no Android",BUTTON,()->{
            try {
                ClipboardManager manager=(ClipboardManager)getSystemService(Context.CLIPBOARD_SERVICE);
                ClipData clip=manager==null?null:manager.getPrimaryClip();
                if(clip!=null&&clip.getItemCount()>0) {
                    CharSequence value=clip.getItemAt(0).coerceToText(this);
                    box.setText(value==null?"":value.toString());
                    toast("Texto do Android carregado");
                } else toast("Nada copiado no Android");
            }catch(Exception e){toast("Clipboard indisponível: cole manualmente no campo");}
        });
        addButton(page,"Colar no Windows (Ctrl + V)",ACCENT,()->sendText("paste",box.getText().toString()));
        addButton(page,"Digitar no Windows (Unicode)",BUTTON,()->sendText("type",box.getText().toString()));
        addButton(page,"Trazer clipboard do Windows",BUTTON,()->requests.execute(()->{
            try{
                String value=call("/api/clipboard",null,true).optString("text","");
                runOnUiThread(()->{box.setText(value);toast("Texto recebido do PC");});
            }catch(Exception e){toast(e.getMessage());}
        }));
        addButton(page,"Copiar texto no Android",BUTTON,()->{
            ClipboardManager clipboard=(ClipboardManager)getSystemService(Context.CLIPBOARD_SERVICE);
            if(clipboard!=null){clipboard.setPrimaryClip(ClipData.newPlainText("MobileDesk",box.getText()));toast("Copiado para Android");}
        });
        page.addView(text("Dica: primeiro selecione o campo de destino no Windows. A ação Colar substitui o clipboard do Windows.",13,MUTED,false));
    }
    private void confirmPower(String title,String action,String confirmation){
        new AlertDialog.Builder(this)
            .setTitle(title)
            .setMessage("O Windows executará o comando em 15 segundos. Arquivos não salvos podem ser perdidos.")
            .setNegativeButton("Cancelar",(dialog,which)->{})
            .setPositiveButton("Confirmar",(dialog,which)->system(action,confirmation))
            .show();
    }
    private void systemPage(){
        heading("Windows 11", "Computador: "+pcName+" • Rede local • Porta 8765");
        addButton(page,"Abrir Terminal / PowerShell",BUTTON,()->system("terminal",null));
        addButton(page,"Bloquear PC",BUTTON,()->system("lock",null));
        addButton(page,"Ctrl + Alt + Del",BUTTON,()->new AlertDialog.Builder(this)
            .setTitle("Proteção do Windows")
            .setMessage("O comando Ctrl+Alt+Del real é protegido. Use Bloquear PC, Ctrl+Shift+Esc ou pressione Ctrl+Alt+Del no teclado físico.")
            .setPositiveButton("OK",null).show());
        addButton(page,"Cancelar desligamento agendado",BUTTON,()->system("cancel_shutdown",null));
        section("Energia");
        addButton(page,"Reiniciar PC",DANGER,()->confirmPower("Reiniciar Windows?","restart","REINICIAR"));
        addButton(page,"Desligar PC",DANGER,()->confirmPower("Desligar Windows?","shutdown","DESLIGAR"));
        section("Pareamento");
        addButton(page,"Desconectar este Android",BUTTON,()->new AlertDialog.Builder(this)
            .setTitle("Desvincular Android?").setMessage("Será necessário usar o PIN novamente.")
            .setNegativeButton("Cancelar",null)
            .setPositiveButton("Desconectar",(dialog,which)->{
                releaseKeys();releaseMouse();token="";prefs.edit().remove("token").apply();showConnect();
            }).show());
        page.addView(text("Não faça redirecionamento da porta 8765 na Internet. Use apenas Wi-Fi doméstico de confiança.",13,MUTED,false));
    }
    private void releaseKeys(){
        for(String key:activeMods)sendKey(key,"up");
        activeMods.clear();
    }
    private void releaseMouse(){
        if(longPressAction!=null)handler.removeCallbacks(longPressAction);
        if(manualLeftHold || dragLeftHold)sendButton("left","up");
        manualLeftHold=false;dragLeftHold=false;
    }
    @Override protected void onPause(){super.onPause();releaseKeys();releaseMouse();}
    @Override protected void onDestroy(){releaseKeys();releaseMouse();requests.shutdown();super.onDestroy();}
}
