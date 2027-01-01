using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

partial class PrimarySwap{
    static void Preview(View v,string file,Func<Control,bool> include){
        v.ResizeView(120);
        using(var bitmap=new Bitmap(v.ClientSize.Width,v.ClientSize.Height))
        using(var g=Graphics.FromImage(bitmap)){
            g.Clear(v.BackColor);
            foreach(Control c in v.Controls.Cast<Control>().Reverse().Where(include)){
                var handle=c.Handle;
                using(var part=new Bitmap(c.Width,c.Height)){
                    c.DrawToBitmap(part,new Rectangle(Point.Empty,c.Size));g.DrawImageUnscaled(part,c.Location);
                }
            }
            bitmap.Save("PrimarySwap-"+file+".png");
        }
    }
    static int Check(){
        try{
            Catalog.Root=Path.Combine(Path.GetTempPath(),"PrimarySwap-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Catalog.Root);
            string a=Application.ExecutablePath,b=Path.Combine(Catalog.Root,"DemoVale.exe");File.Copy(a,b);
            var link=Link(Path.Combine(Catalog.Root,"sample.lnk"));link.TargetPath=b;link.Save();
            if(!Catalog.Same(Catalog.Resolve(link.FullName),b))return 2;
            var g=new Game{Name=Lang.T("星環の城"),FileName=a,Target=@"\\.\DISPLAY2"};
            var h=new Game{Name="Demo Vale",FileName=b,Target=@"\\.\DISPLAY1"};
            Catalog.Save(new List<Game>{g,h});
            if(!Processes.Scan(Catalog.Load()).ContainsKey((uint)Process.GetCurrentProcess().Id))return 3;
            var screens=new List<Display>{new Display{name=h.Target,main=true,m=new Display.Mode{width=2560,height=1440}},new Display{name=g.Target,m=new Display.Mode{x=-2560,width=2560,height=1440}}};
            foreach(var m in screens.Select(d=>d.m).Concat(new[]{
                new Display.Mode{x=2560,y=-560,width=1440,height=2560},
                new Display.Mode{x=-700,y=-2160,width=3840,height=2160},
                new Display.Mode{x=0,y=1440,width=1365,height=767}})){
                var box=NumberBounds(m);
                if(Math.Abs(box.Left+box.Right-2*m.x-m.width)>1||Math.Abs(box.Top+box.Bottom-2*m.y-m.height)>1)return 22;
            }
            var w=new Watcher();var changes=new List<string>();w.Read=()=>screens.Select(d=>new Display{name=d.name,m=d.m,main=d.main}).ToList();w.Apply=(all,d)=>{changes.Add(d.name);var offset=d.m;foreach(var item in screens){item.m=Display.Shift(item.m,offset);item.main=item.name==d.name;}};
            var set=new Dictionary<uint,Game>{{1,g}};w.Tick(set);w.Tick(set);set.Clear();w.Tick(set);
            if(!changes.SequenceEqual(new[]{g.Target,h.Target}))return 4;
            using(var f=new PrimarySwap(true)){
                f.startup=Path.Combine(Catalog.Root,"startup-test.lnk");
                f.login.Checked=true;f.Login();
                dynamic shortcut=Link(f.startup);
                if(!File.Exists(f.startup)||!Catalog.Same(shortcut.TargetPath,Application.ExecutablePath)||shortcut.Arguments!="--tray")return 46;
                f.login.Checked=false;f.Login();
                if(File.Exists(f.startup))return 47;
                if(!WindowProbe.Check(f.Handle))return 5;
                bool savedEnglish=Lang.English;
                f.SwitchLanguage();Lang.Load();
                if(Lang.English==savedEnglish||f.add.Text!=(Lang.English?"+ Add":Lang.T("＋ 追加")))return 40;
                f.SwitchLanguage();Lang.Load();
                if(Lang.English!=savedEnglish||f.Current.Name!=g.Name||f.edit.Text!=(Lang.English?"Game settings":Lang.T("ゲームの設定")))return 41;
                File.Delete(Path.Combine(Catalog.Root,"language.txt"));
                f.map.all=screens;f.SelectGame();
                for(int i=0;i<Skin.Names.Length;i++){
                    Skin.Save(i);Skin.Set(0);Skin.Load();if(Skin.Index!=i)return 11;
                    f.PaintTheme();
                foreach(int dpi in new[]{96,120,144,168,192}){
                    f.ResizeView(dpi);foreach(Control c in f.Controls){var handle=c.Handle;}
                    using(var bmp=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
                        using(var graphics=Graphics.FromImage(bmp)){
                            graphics.Clear(f.BackColor);
                            foreach(Control c in f.Controls.Cast<Control>().Reverse()){
                                if(c is Welcome)continue;
                                using(var part=new Bitmap(c.Width,c.Height)){
                                    c.DrawToBitmap(part,new Rectangle(Point.Empty,c.Size));
                                    graphics.DrawImageUnscaled(part,c.Left,c.Top);
                                }
                            }
                        }
                        if(dpi==120)bmp.Save("theme"+i+".png");
                    }
                }
                } File.Delete(Path.Combine(Catalog.Root,"theme.txt")); f.Assign(h.Target);if(Catalog.Load()[0].Target!=h.Target)return 6;
                f.Register(b);if(f.games.Count!=2||f.list.SelectedIndex!=1)return 7;
                f.Commit(new List<Game>(),0);Preview(f,"FirstRun",c=>c!=f.map&&c!=f.list&&c!=f.edit&&c!=f.note);f.Register(link.FullName);if(Catalog.Load().Count!=1||f.Current.Name!=Catalog.Title(b))return 8;
                f.Commit(new List<Game>(),0);
                using(var pick=new Picker(f.games)){
                    if(!pick.TestSelection(b))return 18;
                    f.Register(pick.Result,pick.WindowTitle);
                }
                if(Catalog.Load().Single().Name!=Lang.T("青空物語"))return 19;
                f.Register(b,Lang.T("名前を変更しない"));if(f.Current.Name!=Lang.T("青空物語"))return 20;
                if(Catalog.DisplayName(b,"   ")!=Catalog.Title(b)||Catalog.DisplayName(b,Lang.T("星環の城"))!=Lang.T("星環の城")||Catalog.CleanTitle(new string('x',99)+"😀").Length!=99)return 21;
                if(Ready(f.Current)||f.configured.Count!=0||f.pause.Enabled)return 13;
                f.Reload(0);if(f.configured.Count!=0||f.map.selected!=null)return 14;
                f.map.all=screens;f.Current.Name=Lang.T("ゲームの例");f.SelectGame();
                Preview(f,"Pending",c=>!(c is Welcome));
                f.UpdateComplete(false);
                if(!f.updateNotice.Text.Contains(Updates.Current.ToString())||f.noticeTimer.Interval!=5000)return 81;
                Preview(f,"Updated",c=>!(c is Welcome));
                f.noticeTimer.Interval=50;
                var deadline=Stopwatch.StartNew();
                while(f.noticeTimer.Enabled&&deadline.ElapsedMilliseconds<2000){
                    Application.DoEvents();System.Threading.Thread.Sleep(10);
                }
                if(f.noticeTimer.Enabled||f.updateNotice.Text.Length!=0)return 82;
                f.Assign(g.Target);if(f.configured.Count!=1||Catalog.Load()[0].Target!=g.Target||!f.pause.Enabled)return 15;
                f.Commit(new List<Game>{g,new Game{Name=Lang.T("追加中"),FileName=b}},1);
                if(f.configured.Count!=1||f.configured[0]!=g||Ready(f.Current))return 16;
                f.paused=true;f.Assign(h.Target);if(!f.paused||f.configured.Count!=2)return 17;
            }
            using(var p=new Picker(new[]{new Game{FileName="OrbitDemo.exe"}}))using(var e=new Editor(new Game{Name=g.Name,FileName="OrbitDemo.exe",Target=g.Target})){if(!p.Check("OrbitDemo.exe"))return 12;foreach(View v in new View[]{p,e}){
                var handle=v.Handle;
                foreach(Control c in v.Controls){var child=c.Handle;}
                v.ResizeView(96);v.ResizeView(144);if(v==p)Preview(v,"Picker",c=>true);else{var mode=v.Controls.OfType<ComboBox>().Single();mode.SelectedIndex=1;Preview(v,"Editor",c=>true);}
            }}
            if(!RemovalDialog.Test())return 44;
            using(var confirm=new RemovalDialog(g.Name))Preview(confirm,"Removal",c=>true);
            using(var offer=new UpdateOffer(new Version(1,4,0)))Preview(offer,"Update",c=>true);
            if(!CheckInfo())return 23;
            File.Delete(b);File.Delete(link.FullName);File.Delete(Path.Combine(Catalog.Root,"games.xml"));Directory.Delete(Catalog.Root);
            Console.WriteLine("PASS");return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 99;}
    }

}
partial class PrimarySwap{
    static bool CheckInfo(){
        var l=new ActivityLog(Catalog.Root);
        for(int i=0;i<205;i++)l.Add("sample-"+i+"-");
        l.Flush();
        var saved=new ActivityLog(Catalog.Root);
        if(saved.Report().Split('\n').Length!=200||!saved.Report().EndsWith("sample-5-")||!saved.Report().Split('\n')[0].Contains("sample-204-"))return false;
        saved.Clear();if(new ActivityLog(Catalog.Root).Report()!="")return false;
        saved.Add(Lang.T("【星環の城】 起動を検出"));
        saved.Add(Lang.T("【星環の城】 メインモニターを 1 から 2 に変更"));
        saved.Add(Lang.T("【星環の城】 指定先で全画面表示を2秒間確認"));
        saved.Add(Lang.T("【星環の城】 メインモニターを 1 に復元"));
        using(var available=new AboutWindow("v1.4.0"))Preview(available,"UpdateBadge",c=>true);
        using(var a=new AboutWindow())using(var h=new HistoryWindow(saved)){
            Preview(a,"About",c=>true);Preview(h,"History",c=>true);
        }
        return true;
    }
}
partial class RemovalDialog{
    internal static bool Test(){
        if(Disabled)return false;
        using(var dialog=new RemovalDialog(Lang.T("星環の城"))){
            if(dialog.Remember)return false;
            dialog.skip.Checked=true;
            dialog.DialogResult=DialogResult.Cancel;
            if(dialog.Remember||Disabled)return false;
            dialog.DialogResult=DialogResult.Yes;
            if(!dialog.Remember||Disabled)return false;
            dialog.skip.Checked=false;
            if(dialog.Remember)return false;
        }
        SetDisabled(true);
        bool remember;
        if(!Disabled||!Confirm(null,new Game(),out remember)||remember)return false;
        using(var menu=new ContextMenuStrip()){AddReset(menu);menu.Items[0].Visible=true;menu.Items[0].PerformClick();}
        return !Disabled;
    }
}
partial class WindowProbe{
    public static bool Check(IntPtr window){
        var r=new Rect{left=-2560,right=0,bottom=1440};
        var a=r;a.left+=3;
        if(!Full(r,r)||Full(a,r))return false;
        var data=new List<string>();
        var p=new WindowProbe((uint)Process.GetCurrentProcess().Id,"",Stopwatch.StartNew(),data.Add);
        p.Sample();p.Sample();
        if(data.Count!=1||!data[0].Contains("HWND="+window.ToInt64().ToString("X")+" "))return false;
        for(int i=0;i<=1900;i+=100)p.Track(window,r,i);
        if(p.Stable)return false;
        p.Track(IntPtr.Zero,r,2000);
        for(int i=2100;i<=4000;i+=100)p.Track(window,r,i);
        if(p.Stable)return false;
        p.Track(window,r,4100);
        if(!p.Stable)return false;
        p.Track(window,a,4200);
        if(p.Stable)return false;
        p.Track(window,a,7000);
        if(p.Stable)return false;
        for(int i=7100;i<=9000;i+=100)p.Track(window,a,i);
        if(!p.Stable)return false;
        p.Track(new IntPtr(12345),a,9100);
        return !p.Stable;
    }
}
partial class Picker{
    internal bool TestSelection(string file){
        AddRow(Lang.T("  青空物語  "),file);Filter();list.SelectedIndex=0;Choose();
        return Result==file&&Catalog.CleanTitle(WindowTitle)==Lang.T("青空物語");
    }
    internal bool Check(string knownPath){
        AddRow(Lang.T("星環の城"),knownPath);
        AddRow(Lang.T("サンプルゲーム"),"SampleGame.exe");AddRow(Lang.T("ゲームランチャー"),"Launcher.exe");
        Filter();if(list.Items.Count!=3||choose.Enabled)return false;
        query.Text="sAMPLE";if(!choose.Enabled||list.Items.Count!=1)return false;
        query.Text=Lang.T("該当なし");if(choose.Enabled)return false;
        query.Text=Lang.T("星環");if(choose.Text!=Lang.T("登録内容を表示"))return false;
        query.Text="";list.SelectedIndex=rows[1]==list.Items[0]?0:1;return list.Items.Count==3;
    }
}
partial class Lang{public static void Samples(){
strings.Add("  青空物語  ","  Azure Story  ");
strings.Add("青空物語","Azure Story");
strings.Add("星環の城","Orbit Quest");
strings.Add("サンプルゲーム","Sample Game");
strings.Add("ゲームランチャー","Game Launcher");
strings.Add("該当なし","No matches");
strings.Add("星環","Orbit");
strings.Add("【星環の城】 起動を検出","[Orbit Quest] Launch detected");
strings.Add("【星環の城】 メインモニターを 1 から 2 に変更","[Orbit Quest] Primary display: 1 → 2 (switched)");
strings.Add("【星環の城】 指定先で全画面表示を2秒間確認","[Orbit Quest] Full screen confirmed for 2 seconds on the selected display");
strings.Add("【星環の城】 メインモニターを 1 に復元","[Orbit Quest] Primary display: 1 restored");
}}
partial class PrimarySwap{
 [STAThread] public static int MainTests(string[] args){
  SetProcessDpiAwarenessContext(new IntPtr(-4));
  Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
  Application.EnableVisualStyles();
  Lang.Samples();Lang.English=args.Contains("--en");var code=Check();if(!SmoothText.Available||SmoothText.failures!=0)throw new Exception("DirectWrite unavailable or failed");return code;
 }
}
class InterfaceTests{[STAThread]static int Main(string[] args){return PrimarySwap.MainTests(args);}}
