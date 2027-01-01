using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

partial class PrimarySwap:View{
    List<Game> games;
    List<Game> configured=new List<Game>();
    bool explainedTray;
    static bool Ready(Game g){return !String.IsNullOrEmpty(g.Target);}
    ListBox list;
    Label state,title,help,note;
    Button pause,edit,add;
    CheckBox login;
    Screens map;
    Timer timer=new Timer{Interval=100};
    Watcher watch=new Watcher();
    NotifyIcon tray;
    bool paused,quit,inTick,testing;
    Dictionary<string,Icon> icons=new Dictionary<string,Icon>();
    Game Current{get{return list.SelectedItem as Game;}}
    string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),StartupName);
    static dynamic Link(string file){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return shell.CreateShortcut(file);
    }
    void ReadStartup(){
        if(!File.Exists(startup)){login.Checked=false;return;}
        dynamic link=Link(startup);
        login.Checked=Catalog.Same(link.TargetPath,Application.ExecutablePath)&&link.Arguments=="--tray";
    }
    void Login(){
        try{
            dynamic l=Link(startup);
            if(File.Exists(startup)&&(!Catalog.Same(l.TargetPath,Application.ExecutablePath)||l.Arguments!="--tray"))
                throw new Exception(Lang.T("別のバージョンで自動起動が設定されています。先に旧版で自動起動を解除してください。"));
            if(login.Checked){l.TargetPath=Application.ExecutablePath;l.Arguments="--tray";l.Save();}
            else if(File.Exists(startup))File.Delete(startup);
        }catch{login.Checked=!login.Checked;throw;}
    }
    public PrimarySwap(bool test):base(864,490,"PrimarySwap 1.3.5"){
        testing=test;watch.Persist=!test;games=Catalog.Load();StartPosition=FormStartPosition.CenterScreen;MinimizeBox=true;
        Put(new Surface{Header=true},0,0,864,74);
        Put(new Surface{Logo=true},24,16,42,42);
        L("PrimarySwap",76,14,179,45,21,true);
        language=B(Lang.English?"日本語":"English",257,18,87,SwitchLanguage);
        state=L("",348,17,183,40,14,true);state.TextAlign=ContentAlignment.MiddleRight;
        pause=B(Lang.T("監視を一時停止"),540,18,145,Toggle);
        themeButton=(ActionButton)B(Lang.T("テーマ  ▾"),697,18,143,Themes);
        themeButton.Themed=true;themeButton.AccessibleName=Lang.T("テーマを変更");
        Put(new Surface(),24,96,282,320);
        Put(new Surface(),322,96,518,320);
        L(Lang.T("ゲーム"),43,111,122,38,19,true);
        add=B(Lang.T("＋ 追加"),187,111,100,()=>{using(var p=new Picker(games))if(p.ShowDialog(this)==DialogResult.OK)Register(p.Result,p.WindowTitle);},true);
        list=Put(new ListBox{DrawMode=DrawMode.OwnerDrawFixed,BorderStyle=BorderStyle.None,IntegralHeight=false,ItemHeight=60},34,161,262,242,15,true);
        list.DrawItem+=(s,e)=>PaintRow(s,e,DrawGame);list.SelectedIndexChanged+=delegate{FinishName(true);SelectGame();};
        SetupActions();
        title=L("",345,108,470,40,20,true);
        help=L("",345,149,470,26,14);
        map=Put(new Screens(),341,179,480,155,14,true);
        map.select=n=>Safe(()=>Assign(n));
        map.MouseMove+=(sender,e)=>{
            int i=Array.FindIndex(map.Boxes(),r=>r.Contains(e.Location));
            if(i<0){RestoreHint();return;}
            var d=map.all[i];
            help.Text=Lang.T("モニター ")+Screens.Num(d.name)+Lang.T("　")+d.m.width+" × "+d.m.height+(d.main?Lang.T("　メイン"):"")+(map.selected==d.name?Lang.T("　起動先"):"");
        };
        map.MouseLeave+=delegate{RestoreHint();};
        note=L("",345,341,319,60,14);
        edit=B(Lang.T("ゲームの設定"),677,352,139,Edit);
        login=Put(new LoginSwitch{Text=Lang.T("Windows にサインインしたら自動で監視を開始"),Cursor=Cursors.Hand},26,432,394,40,14);
        B(Lang.T("動作履歴"),424,433,95,()=>OpenDetails(true));
        aboutButton=B(Lang.T("バージョン情報"),529,433,133,()=>OpenDetails(false));
        B(Lang.T("モニター番号を表示"),672,433,168,Identify);
        dropZone=Put(new Welcome{DropZone=true,Cursor=Cursors.Hand,AccessibleName=Lang.T("ゲームを追加")},41,164,248,227);
        guide=Put(new Welcome(),346,202,477,199);
        dropZone.Click+=delegate{add.PerformClick();};
        Drops(dropZone,Register);Drops(guide,Register);
        PaintTheme();
        Drops(this,Register);Drops(list,Register);Drops(map,Register);
        map.all=Display.Read();Reload(0);
        if(test)return;
        watch.Log=history.Add;
        login.Click+=delegate{Safe(Login);};
        var menu=new ContextMenuStrip{Renderer=new MenuStyle()};
        menu.Items.Add(Lang.T("設定を開く"),null,delegate{Reveal();});
        var toggle=menu.Items.Add(Lang.T("監視を一時停止"),null,delegate{Safe(Toggle);});
        menu.Opening+=delegate{toggle.Text=pause.Text;toggle.Enabled=pause.Enabled;};
        menu.Items.Add(Lang.T("テーマを変更"),null,delegate{Reveal();Themes();});
        menu.Items.Add(Lang.T("動作履歴"),null,delegate{Safe(()=>OpenDetails(true));});
        menu.Items.Add(Lang.T("更新を確認"),null,delegate{ManualCheck();});
        menu.Items.Add(Lang.T("バージョン情報"),null,delegate{Safe(()=>OpenDetails(false));});
        RemovalDialog.AddReset(menu);
        menu.Items.Add(Lang.T("終了"),null,delegate{quit=true;Close();});
        tray=new NotifyIcon{Icon=Icon,ContextMenuStrip=menu,Text="PrimarySwap",Visible=true};
        tray.BalloonTipClicked+=delegate{if(offer!=null&&!checking&&UpdatePrefs.Auto)OpenOffer();};
        Status();tray.DoubleClick+=delegate{Reveal();};
        timer.Tick+=delegate{Poll();};
        Shown+=delegate{history.Add("PrimarySwap "+Application.ProductVersion+Lang.T(" 起動　監視対象 ")+configured.Count+Lang.T(" 件"));history.Flush();timer.Start();};
    }
    Welcome dropZone,guide;
    ActionButton themeButton;
    void PaintTheme(){
        BackColor=Skin.Bg;ForeColor=Skin.Ink;
        foreach(Control c in Controls){
            c.ForeColor=Skin.Ink;
            c.BackColor=c==login?Skin.Bg:Skin.Card;
        }
        note.ForeColor=help.ForeColor=Skin.Muted;
        Status();DarkBar();Invalidate(true);
    }
    void Themes(){
        var m=new ContextMenuStrip{Renderer=new MenuStyle(),ShowImageMargin=false,Font=themeButton.Font};
        for(int i=0;i<Skin.Names.Length;i++){
            int id=i;var item=m.Items.Add((i==Skin.Index?"●  ":"    ")+Skin.Names[i]);
            item.Padding=new Padding(P(6),P(6),P(10),P(6));
            item.Click+=delegate{Safe(()=>{Skin.Save(id);PaintTheme();});};
        }
        m.Closed+=delegate{BeginInvoke((Action)(()=>m.Dispose()));};
        m.Show(themeButton,new Point(0,themeButton.Height+P(4)));
    }
    public override void ResizeView(int dpi){
        base.ResizeView(dpi);help.Height=P(games.Count==0?51:26);list.ItemHeight=P(60);map.zoom=scale;PositionName();
    }
    void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();if(!watch.Busy)Safe(RefreshScreens);}
    void RefreshScreens(){map.all=Display.Read();SelectGame();}
    protected override void OnActivated(EventArgs e){base.OnActivated(e);if(map!=null&&!watch.Busy)Safe(RefreshScreens);}
    void DrawGame(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=list.Items.Count)return;
        var game=(Game)list.Items[e.Index];var r=e.Bounds;var g=e.Graphics;
        bool current=(e.State & DrawItemState.Selected)!=0;
        using(var fill=new SolidBrush(Skin.Card))g.FillRectangle(fill,r);
        r.Inflate(-P(6),-P(4));int mid=r.Top+r.Height/2;
        if(current)Skin.Box(g,r,P(9),Skin.Tint,Color.Transparent);
        var icon=icons[game.FileName];
        g.DrawIcon(icon??SystemIcons.Application,new Rectangle(P(16),mid-P(16),P(32),P(32)));
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
        SmoothText.DrawText(g,game.Name,list.Font,new Rectangle(P(54),r.Y,r.Width-P(60)-P(Ready(game)?29:61),r.Height),ink,flags);
        int chipWidth=P(Ready(game)?29:61);
        var chip=new Rectangle(r.Right-chipWidth-P(9),mid-P(13),chipWidth,P(26));
        Skin.Box(g,chip,P(7),Skin.Screen,Color.Transparent,current&&Ready(game));
        SmoothText.DrawText(g,Ready(game)?Screens.Num(game.Target):Lang.T("未設定"),list.Font,chip,current&&Ready(game)?Color.White:muted,flags|TextFormatFlags.HorizontalCenter);
    }
    void Reload(int index){
        configured=games.Where(Ready).ToList();
        list.BeginUpdate();list.Items.Clear();
        foreach(var g in games){
            if(!icons.ContainsKey(g.FileName)){
                Icon icon=null;try{icon=Icon.ExtractAssociatedIcon(g.FileName);}catch{}
                icons[g.FileName]=icon;
            }
            list.Items.Add(g);
        }
        if(games.Count>0)list.SelectedIndex=Math.Max(0,Math.Min(index,games.Count-1));
        list.EndUpdate();SelectGame();Status();
        if(!testing)watch.Reset(configured);
    }
    void Status(){
        state.ForeColor=paused?(Skin.Dark?Color.Orange:Color.SaddleBrown):configured.Count==0?muted:Skin.Dark?Color.FromArgb(93,226,187):Color.FromArgb(7,120,91);
        if(((ActionButton)pause).Primary!=paused){((ActionButton)pause).Primary=paused;pause.Invalidate();}
        state.Text=paused?Lang.T("●  監視を一時停止中"):games.Count==0?Lang.T("●  ゲームの追加待ち"):configured.Count==0?Lang.T("●  起動先の選択待ち"):(Lang.English?"●  Watching "+configured.Count+(configured.Count==1?" game":" games"):"●  "+configured.Count+Lang.T(" 件のゲームを監視中"));
        pause.Enabled=paused||configured.Count>0;
        pause.Text=paused?Lang.T("監視を再開"):watch.Busy?Lang.T("元に戻して停止"):Lang.T("監視を一時停止");
        add.Enabled=!watch.Busy;map.Enabled=edit.Enabled=Current!=null&&!watch.Busy;
        if(tray!=null){tray.Text="PrimarySwap  "+state.Text;TrayMark();}
    }
    Icon trayIcon;
    int trayStyle=-1;
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr handle);
    void TrayMark(){
        var style=Skin.Index+(paused?100:0);
        if(style==trayStyle)return;
        using(var img=new Bitmap(32,32))using(var g=Graphics.FromImage(img)){
            Skin.Mark(g,32);
            if(paused){
                g.FillEllipse(Brushes.Orange,14,14,18,18);
                g.FillRectangle(Brushes.Black,19,18,3,10);g.FillRectangle(Brushes.Black,25,18,3,10);
            }
            var h=img.GetHicon();
            try{
                var icon=(Icon)Icon.FromHandle(h).Clone();tray.Icon=icon;
                if(trayIcon!=null)trayIcon.Dispose();trayIcon=icon;trayStyle=style;
            }finally{DestroyIcon(h);}
        }
    }
    void RestoreHint(){if(Current!=null)help.Text=Lang.T("ゲームを表示する画面を選んでください。");}
    void SelectGame(){
        var g=Current;
        bool empty=games.Count==0;
        guide.Visible=dropZone.Visible=empty;
        list.Visible=map.Visible=edit.Visible=note.Visible=!empty;
        help.Height=P(empty?51:26);
        map.selected=g==null?null:g.Target;map.Invalidate();
        title.Text=g==null?Lang.T("ゲームの起動先を設定"):(Lang.English?"Display for "+g.Name:g.Name+Lang.T("を映すモニター"));
        help.Text=g==null?Lang.T("毎回メインモニターで開くゲーム向けのツールです。\n起動済みのゲームは移動しません。"):Lang.T("ゲームを表示する画面を選んでください。");
        if(!watch.Busy)note.Text=g==null?Lang.T("登録後は普段どおりゲームを起動できます。"):!Ready(g)?Lang.T("起動先を選ぶまで、このゲームは監視しません。"):map.all.Any(d=>d.name==g.Target)?Lang.T("変更は自動で保存されます。"):Lang.T("起動先が未接続です。選び直してください。");
        Status();
    }
    void Commit(List<Game> next,int index){
        if(watch.Busy)throw new Exception(Lang.T("画面の復元後にもう一度お試しください。"));
        Catalog.Save(next);games=next;Reload(index);
    }
    void Register(string input){Register(input,null);}
    void Register(string input,string windowTitle){
        var file=Catalog.Resolve(input);
        if(Catalog.Same(file,Application.ExecutablePath))throw new Exception(Lang.T("ゲーム本体を選んでください。"));
        int i=games.FindIndex(g=>Catalog.Same(g.FileName,file));
        if(i>=0){list.SelectedIndex=i;if(Ready(Current))note.Text=Lang.T("すでに登録されています。");return;}
        RefreshScreens();
        var next=games.ToList();
        next.Add(new Game{FileName=file,Name=Catalog.DisplayName(file,windowTitle),Target=null});
        Commit(next,next.Count-1);
    }
    void Assign(string n){
        if(Current==null||watch.Busy)return;
        int i=list.SelectedIndex;var next=games.ToList();var g=Current;
        next[i]=new Game{Name=g.Name,FileName=g.FileName,Target=n,Seconds=g.Seconds};
        Catalog.Save(next);
        g.Target=n;
        configured=games.Where(Ready).ToList();
        if(!testing)watch.Reset(configured);
        list.Invalidate(list.GetItemRectangle(i));
        SelectGame();
        note.Text=paused?Lang.T("保存しました。監視を再開すると有効になります。"):Lang.T("保存しました。次回の起動から反映します。");
    }
    void Edit(){
        int i=list.SelectedIndex;if(i<0)return;
        using(var d=new Editor(Current)){
            var r=d.ShowDialog(this);var next=games.ToList();
            if(r==DialogResult.Yes){DeleteEntry(games[i],d.RememberRemoval);return;}
            else if(r==DialogResult.OK){
                if(Catalog.Same(d.Result.FileName,Application.ExecutablePath)||games.Any(g=>g!=Current&&Catalog.Same(g.FileName,d.Result.FileName)))throw new Exception(Lang.T("別のゲーム本体を選んでください。"));
                next[i]=d.Result;
            }else return;
            Commit(next,i);
        }
    }
    void Toggle(){
        if(inTick)return;
        watch.Restore();if(paused)watch.Reset(configured);
        paused=!paused;history.Add(paused?Lang.T("監視を一時停止"):Lang.T("監視を再開"));history.Flush();Status();RefreshScreens();
    }
    bool changed,asleep,resumed;
    protected override void WndProc(ref Message m){
        if(m.Msg==0x7e)changed=true;
        if(m.Msg==0x218){
            int code=m.WParam.ToInt32();
            if(code==4){asleep=true;noticeGate.Reset();}
            if(code==7||code==18){noticeGate.Reset();asleep=false;resumed=true;}
        }
        base.WndProc(ref m);
    }
    void Poll(){
        if(inTick||asleep)return;
        inTick=true;
        try{
            if(changed||resumed){
                bool wake=resumed;resumed=changed=false;
                if(wake||watch.LayoutChanged()){
                    history.Add(wake?Lang.T("スリープから復帰"):Lang.T("モニター構成の変更を検出"));
                    watch.Restore();
                    watch.Reset(configured);
                }
                if(!watch.Busy)RefreshScreens();
            }
            if(paused||configured.Count==0)return;
            var text=watch.Tick(Processes.Scan(configured));
            if(text!=null){Status();note.Text=text;if(text.StartsWith(Lang.T("起動先が未接続"))&&tray!=null)tray.ShowBalloonTip(4000,"PrimarySwap",text,ToolTipIcon.Warning);}
        }catch(Exception ex){
            paused=true;string msg=ex.Message;
            history.Add(Lang.T("監視エラーで一時停止（")+ex.GetType().Name+Lang.T("）"));
            try{watch.Restore();}catch{msg+=Lang.T(" メイン画面を手動で戻してください。");}
            Status();note.Text=msg;tray.ShowBalloonTip(5000,Lang.T("監視を停止しました"),msg,ToolTipIcon.Warning);
        }finally{inTick=false;history.Flush();}
    }
    static Rectangle NumberBounds(Display.Mode m){
        const int width=150,height=110;
        return new Rectangle(m.x+(m.width-width)/2,m.y+(m.height-height)/2,width,height);
    }
    void Identify(){
        var forms=new List<Form>();
        foreach(var d in Display.Read()){
            var f=new Form{FormBorderStyle=FormBorderStyle.None,TopMost=true,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Bounds=NumberBounds(d.m)};
            f.Controls.Add(new SmoothLabel{Dock=DockStyle.Fill,Text=Screens.Num(d.name),Font=new Font("Segoe UI",40,FontStyle.Bold),TextAlign=ContentAlignment.MiddleCenter,BackColor=blue,ForeColor=white});
            forms.Add(f);f.Show(this);
        }
        var t=new Timer{Interval=2500};t.Tick+=delegate{t.Dispose();foreach(var f in forms)f.Dispose();};t.Start();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        FinishName(true);if(!quit&&e.CloseReason==CloseReason.UserClosing){
            e.Cancel=true;Hide();
            if(!explainedTray&&tray!=null){
                explainedTray=true;
                tray.ShowBalloonTip(3500,Lang.T("PrimarySwap はトレイに常駐しています"),Lang.T("アイコンをダブルクリックすると設定が開きます。終了は右クリックから選べます。"),ToolTipIcon.Info);
            }
            return;
        }
        timer.Stop();
        try{watch.Restore();}catch(Exception ex){MessageBox.Show(Lang.T("画面の復元に失敗しました。")+ex.Message);}
        base.OnFormClosing(e);
    }
    bool resourcesReleased;
    protected override void Dispose(bool disposing){
        if(disposing && !resourcesReleased){
            // Close() and the outer using block can both call Dispose().
            resourcesReleased=true;if(actions!=null)actions.Dispose();
            if(noticeTimer!=null)noticeTimer.Dispose();
            if(updateTimer!=null)updateTimer.Dispose();
            timer.Dispose();
            if(watch.Busy)try{watch.Restore();}catch{}
            if(!testing&&!installed){history.Add(Lang.T("PrimarySwap 終了"));history.Flush();}
            if(tray!=null){
                var menu=tray.ContextMenuStrip;
                tray.Visible=false;
                tray.ContextMenuStrip=null;
                tray.Dispose();
                tray=null;
                if(menu!=null)menu.Dispose();
            }
            if(trayIcon!=null){trayIcon.Dispose();trayIcon=null;}
            foreach(var icon in icons.Values)if(icon!=null)icon.Dispose();
            icons.Clear();
        }
        base.Dispose(disposing);
    }
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [STAThread] static int Main(string[] args){
        SetProcessDpiAwarenessContext(new IntPtr(-4));Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();
        if(args.Contains("--check"))return 2; // Diagnostics are only available in the test runner.
        bool owner;
        using(var ev=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\ScreenLaunch09",out owner)){
            Guid handoff=Updates.Handoff(args);
            if(handoff!=Guid.Empty){
                if(owner||!Updates.Pending(handoff))return 1;
            }else if(!owner){ev.Set();return 0;}
            try{
                ImportSettings(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ScreenLaunch"), Catalog.Root);
                Lang.Load();Skin.Load();Recovery.Check(Display.Read,Display.Apply,q=>MessageBox.Show(q,"PrimarySwap",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes);
                if(!Catalog.CheckData(q=>MessageBox.Show(q,"PrimarySwap",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes))return 1;
                using(var f=new PrimarySwap(false)){
                bool startHidden=StartHidden(args,handoff);
                f.Shown+=delegate{
                    if(handoff!=Guid.Empty)Updates.Confirm(Application.ExecutablePath,handoff);
                    f.Safe(delegate{
                        ImportStartup(Environment.GetFolderPath(Environment.SpecialFolder.Startup),Application.ExecutablePath);
                        f.ReadStartup();
                    });
                    f.SetupUpdates();
                    if(handoff!=Guid.Empty)f.UpdateComplete(startHidden);
                };
                f.timer.Tick+=delegate{if(ev.WaitOne(0))f.Reveal();};
                if(args.Contains("--paused")){f.paused=true;f.Status();}
                if(startHidden){f.Opacity=0;f.ShowInTaskbar=false;f.Shown+=delegate{f.Hide();f.Opacity=1;f.ShowInTaskbar=true;};}
                Application.Run(f);
            }}catch(OperationCanceledException){return 1;}catch(Exception e){MessageBox.Show(e.Message,"PrimarySwap");return 1;}
        }
        return 0;
    }

}
