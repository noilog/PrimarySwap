using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;

internal partial class WindowProbe
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect {public int left,top,right,bottom;}
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct MonitorInfo {
        public int size;
        public Rect bounds,work;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
    }
    delegate bool Visitor(IntPtr w,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor v,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w,out Rect r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr w,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr m,ref MonitorInfo info);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);

    readonly Stopwatch clock;
    readonly Action<string> write;
    readonly string target;
    readonly uint process;
    string last;
    long since=-1;
    bool reported;
    IntPtr candidate;
    public WindowProbe(uint pid,string device,Stopwatch time,Action<string> output){
        process=pid;target=device;clock=time;write=output;
    }
    public void Mark(string text){
        write("+"+clock.ElapsedMilliseconds+"ms "+text);
    }
    static bool Full(Rect a,Rect b){
        return Math.Abs((long)a.left-b.left)<=2 && Math.Abs((long)a.top-b.top)<=2 &&
            Math.Abs((long)a.right-b.right)<=2 && Math.Abs((long)a.bottom-b.bottom)<=2;
    }
    public bool Stable {get{return reported;}}
    public bool Matching {get{return candidate!=IntPtr.Zero;}}
    long previous=-1;
    Rect lastRect;
    void Track(IntPtr match,Rect bounds,long now){
        if(match!=candidate||!bounds.Equals(lastRect)||now-previous>500||match==IntPtr.Zero){
            candidate=match;lastRect=bounds;since=now;reported=false;
        }
        previous=now;
        if(match!=IntPtr.Zero&&!reported&&now-since>=2000){
            Mark(Lang.T("指定先で全画面相当が2秒継続（初観測 +")+since+Lang.T("ms）"));reported=true;
        }
    }
    public void Sample(){
        try {
            IntPtr old=SetThreadDpiAwarenessContext(new IntPtr(-4));
            try {Read();} finally {if(old!=IntPtr.Zero)SetThreadDpiAwarenessContext(old);}
        } catch(Exception e){Track(IntPtr.Zero,new Rect(),clock.ElapsedMilliseconds);Mark(Lang.T("計測エラー ")+e.Message);}
    }
    void Read(){
        var rows=new List<string>();
        IntPtr match=IntPtr.Zero;Rect box=new Rect();
        bool ok=EnumWindows(delegate(IntPtr w,IntPtr unused){
            uint pid;
            GetWindowThreadProcessId(w,out pid);
            if(pid!=process)return true;
            Rect r;
            var m=new MonitorInfo{size=Marshal.SizeOf(typeof(MonitorInfo))};
            string id="HWND="+w.ToInt64().ToString("X");
            if(!GetWindowRect(w,out r)||!GetMonitorInfo(MonitorFromWindow(w,2),ref m)){
                rows.Add(id+Lang.T(" 位置取得不可"));return true;
            }
            bool visible=IsWindowVisible(w),mini=IsIconic(w);
            bool full=visible&&!mini&&Full(r,m.bounds);
            if(full&&target==m.name&&(match==IntPtr.Zero||candidate==w)){match=w;box=r;}
            rows.Add(id+" "+(!visible?Lang.T("非表示"):mini?Lang.T("最小化"):Lang.T("表示"))+" "+m.name+
                Lang.T(" 左上(")+r.left+","+r.top+") "+(r.right-r.left)+"x"+(r.bottom-r.top)+
                (full?Lang.T(" 全画面相当"):""));
            return true;
        },IntPtr.Zero);
        rows.Sort(StringComparer.Ordinal);
        string state=!ok?Lang.T("列挙失敗"):rows.Count==0?Lang.T("ウィンドウなし"):string.Join(" | ",rows);
        if(state!=last){Mark(state);last=state;}
        Track(ok?match:IntPtr.Zero,box,clock.ElapsedMilliseconds);
    }
}
