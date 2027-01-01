using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
class Verify {
    static List<Display> live;
    static int count;
    static Display D(int i){return new Display{name=@"\\.\DISPLAY"+i,main=i==1,m=new Display.Mode{x=(i-1)*1920,width=1920,height=1080}};}
    static List<Display> Read(){return live.Select(d=>new Display{name=d.name,m=d.m,main=d.main}).ToList();}
    static void Apply(List<Display> list,Display d){
        count++;var origin=d.m;
        foreach(var s in live){s.m=Display.Shift(s.m,origin);s.main=d.name==s.name;}
    }
    static Watcher Start(){
        count=0;live=new List<Display>{D(1),D(2)};
        return new Watcher{Persist=true,Read=Read,Apply=Apply};
    }
    static Dictionary<uint,Game> Run(int sec=-1){return new Dictionary<uint,Game>{{400000001,new Game{Target=D(2).name,Seconds=sec}}};}
    static void Assert(bool b,string title){if(!b)throw new Exception(title);Console.WriteLine("PASS "+title);}
    static void Throws(Action f,string label){try{f();}catch(Exception){Assert(true,label);return;}throw new Exception(label);}
    [STAThread]static int Main(string[] args){
     try{
        Catalog.Root=Path.Combine(Path.GetTempPath(),"SLQA-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Catalog.Root);
        var none=new Dictionary<uint,Game>();
        var w=Start();w.Tick(Run());w.Tick(none);Assert(!w.Busy&&live[0].main&&count==2,"game exit during launch");
        w=Start();w.Tick(Run());w.Tick(Run());Assert(w.Busy&&count==1,"wait for exit");w.Restore();w.Restore();Assert(count==2,"stop twice");
        w=Start();Assert(w.ReadyForUpdate(null)&&count==0,"idle manual update");
        w.Tick(Run());var approval=w.Session;
        Assert(!w.ReadyForUpdate(null)&&w.Busy&&count==1,"no approval leaves monitoring intact");
        Assert(w.ReadyForUpdate(approval)&&live[0].main&&!w.Busy&&count==2,"restore before update");
        w.Tick(none);w.Tick(Run());
        Assert(!w.ReadyForUpdate(approval)&&w.Busy,"reject stale approval");
        w.Apply=(a,b)=>{throw new IOException();};
        Throws(()=>w.ReadyForUpdate(w.Session),"failed restore blocks update");
        w.Apply=Apply;w.Restore();
        w=Start();double age=89.9;w.Elapsed=()=>age;w.Tick(Run(0));w.Tick(Run(0));Assert(w.Busy,"before 90s");age=90;w.Tick(Run(0));Assert(!w.Busy&&live[0].main,"90s fallback");
        w=Start();age=2;w.Elapsed=()=>age;w.Tick(Run(3));w.Tick(Run(3));Assert(w.Busy,"before delay");age=3;w.Tick(Run(3));Assert(!w.Busy&&live[0].main,"delay reached");
        w=Start();var both=Run();both.Add(55,new Game{Target=D(2).name});w.Tick(both);w.Tick(both);w.Tick(none);Assert(!w.Busy&&count==2,"simultaneous launches");
        w=Start();w.Tick(Run());w.Tick(both);both.Remove(400000001);w.Tick(both);w.Tick(both);Assert(count==2&&!w.Busy,"second launch skipped during switch");
        w=Start();live.RemoveAt(1);w.Tick(Run());Assert(count==0&&!w.Busy,"missing target");
        w=Start();w.Tick(Run());live.RemoveAt(0);Assert(w.LayoutChanged(),"unplug detected");Throws(w.Restore,"old primary disconnected");Assert(count==1&&!w.Busy,"no stale apply");
        w=Start();w.Tick(Run());live.Add(D(3));Throws(w.Restore,"third monitor connected");Assert(count==1,"new arrangement preserved");
        w=Start();w.Tick(Run());live[0].m.x+=100;Throws(w.Restore,"manual layout changed");
        w=Start();w.Tick(Run());Recovery.Check(Read,Apply,s=>true);Assert(live[0].main&&count==2,"restart accept");Recovery.Check(Read,Apply,s=>true);Assert(count==2,"recovery once only");
        w=Start();w.Tick(Run());Recovery.Check(Read,Apply,s=>false);Assert(live[1].main&&count==1,"restart decline");
        w=Start();w.Tick(Run());live.Add(D(3));Recovery.Check(Read,Apply,s=>true);Assert(count==1,"restart different topology");
        w=Start();w.Tick(Run());w.Apply=(a,b)=>{throw new IOException();};Throws(w.Restore,"restore failure");Recovery.Check(Read,Apply,s=>true);Assert(count==2&&live[0].main,"retry after failure");
        w=Start();w.Apply=(a,b)=>{throw new IOException();};Throws(()=>w.Tick(Run()),"partial switch");w.Apply=Apply;w.Restore();Assert(live[0].main&&count==1,"partial rollback");
        w=Start();w.Tick(Run());
        using(var form=new PrimarySwap(true)){
            var f=BindingFlags.NonPublic|BindingFlags.Instance;
            typeof(PrimarySwap).GetField("watch",f).SetValue(form,w);
            var hwnd=form.Handle;
            var poll=typeof(PrimarySwap).GetMethod("Poll",f);
            var wnd=typeof(PrimarySwap).GetMethod("WndProc",f);
            foreach(int code in new int[]{4,18}){
                var msg=Message.Create(hwnd,0x218,new IntPtr(code),IntPtr.Zero);
                wnd.Invoke(form,new object[]{msg});poll.Invoke(form,null);
                Assert(code==4?w.Busy:!w.Busy&&live[0].main,code==4?"sleep signal":"resume signal");
            }
        }
        var log=new ActivityLog(Catalog.Root);
        Assert(log.Report().Contains("スリープから復帰"),"resume history");
        w=Start();w.Log=log.Add;w.Tick(Run());w.Tick(none);log.Flush();
        var lines=new ActivityLog(Catalog.Root).Report();
        Assert(lines.Contains("起動を検出")&&lines.Contains("1 から 2 に変更")&&lines.Contains("ゲームの終了を検出")&&lines.Contains("1 に復元"),"launch / switch / exit / restore history");
        w=Start();live.RemoveAt(1);w.Log=log.Add;w.Tick(Run());Assert(log.Report().Contains("未接続"),"missing monitor history");
        log.Clear();Directory.Delete(Catalog.Root);return 0;
     }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
