using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;

public class Game {
    public string Name, FileName, Target;
    public int Seconds;
    public override string ToString(){return Name;}
}
static class Catalog {
    public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PrimarySwap");
    static string Data {get{return Path.Combine(Root,"games.xml");}}
    static System.Xml.Serialization.XmlSerializer serializer=new System.Xml.Serialization.XmlSerializer(typeof(List<Game>));
    public static List<Game> Load(){
        if(!File.Exists(Data))return new List<Game>();
        List<Game> rows;
        using(var f=File.OpenRead(Data))
        using(var reader=System.Xml.XmlReader.Create(f,new System.Xml.XmlReaderSettings{MaxCharactersInDocument=16777216,DtdProcessing=System.Xml.DtdProcessing.Prohibit})){
            try{rows=(List<Game>)serializer.Deserialize(reader);while(reader.Read()){}}
            catch(InvalidOperationException ex){throw new InvalidDataException("Invalid game data",ex);}
            catch(System.Xml.XmlException ex){throw new InvalidDataException("Invalid XML",ex);}
        }
        if(rows==null||rows.Any(g=>g==null||String.IsNullOrWhiteSpace(g.Name)||String.IsNullOrWhiteSpace(g.FileName)
            ||g.FileName.IndexOfAny(Path.GetInvalidPathChars())>=0||!g.FileName.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)
            ||g.Seconds < -1||g.Seconds>600||(!String.IsNullOrEmpty(g.Target)&&!ValidScreen(g.Target))))
            throw new InvalidDataException("Invalid game settings");
        return rows;
    }
    internal static bool ValidScreen(string name){
        return name!=null&&System.Text.RegularExpressions.Regex.IsMatch(name,@"\A\\\\\.\\DISPLAY[0-9]+\z");
    }
    internal static bool Quarantine(string path,Func<string,bool> ask,bool display){
        string backup=path+"."+Guid.NewGuid().ToString("N")+".bak";
        string message=Lang.English
            ?(display?"Unreadable display recovery record. Check your main display manually. Keep the current display layout and archive the record?":"Game settings are damaged. Archive the file and start with an empty game list?")
            :(display?"復旧記録が破損しています。メイン画面を手動で確認してください。現在の画面配置を維持して記録を退避しますか？":"ゲーム登録データが破損しています。ファイルを退避し、空の一覧で起動しますか？");
        if(!ask(message+(Lang.English?"\nNo exits without changing this file.\nBackup: ":"\n「いいえ」でこのファイルを変更せず終了します。\n退避先　")+backup))return false;
        File.Move(path,backup);return true;
    }
    internal static bool CheckData(Func<string,bool> ask){
        try{Load();return true;}
        catch(InvalidDataException){return Quarantine(Data,ask,false);}
    }
    public static void Save(List<Game> games){
        Directory.CreateDirectory(Root);
        string temp=Data+".tmp";
        using(var f=File.Create(temp))serializer.Serialize(f,games);
        if(File.Exists(Data))File.Replace(temp,Data,null);else File.Move(temp,Data);
    }
    public static bool Same(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    public static string Resolve(string path){
        if(Same(Path.GetExtension(path),".lnk")){
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            path=shell.CreateShortcut(Path.GetFullPath(path)).TargetPath;
        }
        if(!File.Exists(path)||!Same(Path.GetExtension(path),".exe"))throw new Exception(Lang.T("ゲーム本体の .exe または .exe を指すショートカットを選んでください。"));
        return Path.GetFullPath(path);
    }
    public static string CleanTitle(string title){
        if(String.IsNullOrWhiteSpace(title))return "";
        string value=new string(title.Where(c=>!Char.IsControl(c)).ToArray()).Trim();
        if(value.Length>100)value=value.Substring(0,Char.IsHighSurrogate(value[99])?99:100).TrimEnd();
        try{return System.Xml.XmlConvert.VerifyXmlChars(value);}catch(System.Xml.XmlException){return "";}
    }
    public static string DisplayName(string file,string windowTitle){
        string text=CleanTitle(windowTitle);
        if(text.Length==0||Same(text,Path.GetFileName(file))||Same(text,Path.GetFileNameWithoutExtension(file)))return Title(file);
        return text;
    }
    public static string Title(string file){
        try{var v=FileVersionInfo.GetVersionInfo(file);
            if(!String.IsNullOrWhiteSpace(v.ProductName))return v.ProductName.Trim();
            if(!String.IsNullOrWhiteSpace(v.FileDescription))return v.FileDescription.Trim();
        }catch{}
        return Path.GetFileNameWithoutExtension(file);
    }
}
static class Processes {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct Entry {
        public uint size, usage, pid;
        public UIntPtr heap;
        public uint module, threads, parent;
        public int priority;
        public uint flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string exe;
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool Process32FirstW(IntPtr h, ref Entry e);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool Process32NextW(IntPtr h, ref Entry e);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool QueryFullProcessImageName(IntPtr p,int flags,StringBuilder text,ref int len);
    public static string Image(uint pid){
        var h=OpenProcess(4096,false,pid);
        if(h==IntPtr.Zero)return null;
        try{
            int len=512;var sb=new StringBuilder(len);
            if(QueryFullProcessImageName(h,0,sb,ref len))return sb.ToString();
            if(Marshal.GetLastWin32Error()!=122)return null;
            len=32768;sb.EnsureCapacity(len);return QueryFullProcessImageName(h,0,sb,ref len)?sb.ToString():null;
        }
        finally{CloseHandle(h);}
    }
    public static Dictionary<uint,Game> Scan(List<Game> games){
        var found=new Dictionary<uint,Game>();
        if(games.Count==0)return found;
        var names=games.ToLookup(g=>Path.GetFileName(g.FileName),StringComparer.OrdinalIgnoreCase);
        var h=CreateToolhelp32Snapshot(2,0);
        if(h==new IntPtr(-1))throw new System.ComponentModel.Win32Exception();
        try{
            var e=new Entry{size=(uint)Marshal.SizeOf(typeof(Entry))};
            if(!Process32FirstW(h,ref e))throw new System.ComponentModel.Win32Exception();
            do{
                if(!names.Contains(e.exe))continue;
                var path=Image(e.pid);
                var candidates=names[e.exe];
                var match=path==null?(candidates.Count()==1?candidates.First():null):candidates.FirstOrDefault(g=>Catalog.Same(path,g.FileName));
                if(match!=null)found[e.pid]=match;
            }while(Process32NextW(h,ref e));
            if(Marshal.GetLastWin32Error()!=18)throw new System.ComponentModel.Win32Exception();
        }finally{CloseHandle(h);}
        return found;
    }
}
class Watcher {
    public Action<string> Log=delegate{};
    string activeName;
    internal string ActiveName=>activeName;
    internal object Session=>original;
    internal bool ReadyForUpdate(object approved){
        if(!Busy)return true;
        if(approved==null||approved!=Session||applying||LayoutChanged())return false;
        Restore();
        return !Busy;
    }
    static string Number(Display d){return d.name.Substring(d.name.LastIndexOf("DISPLAY",StringComparison.Ordinal)+7);}
    void Event(string text){Log(Lang.T("【")+activeName+Lang.T("】 ")+text);}
    HashSet<uint> seen=new HashSet<uint>();
    public void Reset(List<Game> games){seen=new HashSet<uint>(Processes.Scan(games).Keys);}
    public Func<List<Display>> Read=Display.Read;
    public Action<List<Display>,Display> Apply=Display.Apply;
    List<Display> original;
    Display primary,switched;
    public bool Persist;
    bool applying;
    public Func<double> Elapsed=null;
    double Age{get{return Elapsed==null?clock.Elapsed.TotalSeconds:Elapsed();}}
    public bool LayoutChanged(){
        if(!Busy)return false;
        var now=Read();var main=now.Single(d=>d.main);
        return main.name!=switched.name||Recovery.Layout(now,main)!=Recovery.Layout(original,switched);
    }
    Stopwatch clock;
    WindowProbe probe;
    int seconds;
    uint active;
    public bool Busy{get{return original!=null;}}
    public void Restore(){
        if(!Busy)return;
        try{RestoreDisplay();}
        catch{Event(Lang.T("復元を完了できませんでした。画面構成を確認してください。"));throw;}
    }
    void RestoreDisplay(){
        if(!Busy)return;
        var live=Read();
        var main=live.Single(d=>d.main);
        var destination=live.Find(d=>d.name==primary.name);
        if(main.name==switched.name&&destination!=null&&Recovery.Layout(live,main)==Recovery.Layout(original,switched)){
            Apply(live,destination);
        }else if(applying&&main.name==primary.name&&Recovery.Layout(live,main)==Recovery.Layout(original,primary)){
            // Cancel any partially staged display changes.
            Apply(live,main);
        }else if(main.name!=primary.name){
            original=null;
            if(Persist)Recovery.Clear();
            throw new Exception(Lang.T("構成が変わったため現在の設定を維持しました。メイン画面を確認してください。"));
        }
        if(Persist)Recovery.Clear();
        original=null;
        Event(Lang.T("メインモニターを ")+Number(primary)+Lang.T(" に復元"));
    }
    public string Tick(Dictionary<uint,Game> current){
        var next=current.FirstOrDefault(p=>!seen.Contains(p.Key));
        if(next.Value!=null){
            foreach(var item in current){
                if(seen.Contains(item.Key))continue;
                Log(Lang.T("【")+item.Value.Name+Lang.T("】 起動を検出"));
                if(Busy||item.Key!=next.Key)Log(Lang.T("【")+item.Value.Name+Lang.T("】 別のゲームの切り替えを優先してスキップ"));
            }
        }
        seen=new HashSet<uint>(current.Keys);
        if(Busy){
            if(current.ContainsKey(active)){
                if(seconds==0)probe.Sample();
                if(seconds<0 || (seconds==0?!probe.Stable&&Age<90:Age<seconds))return null;
            }
            Event(!current.ContainsKey(active)?Lang.T("ゲームの終了を検出"):seconds>0?seconds+Lang.T(" 秒経過"):probe.Stable?Lang.T("指定先で全画面表示を2秒間確認"):Lang.T("全画面表示を確認できず90秒経過"));
            Restore();
            return Lang.T("元のメインモニターに戻しました。");
        }
        if(next.Value==null)return null;
        var game=next.Value;activeName=game.Name;
        var all=Read();
        var target=all.Find(d=>d.name==game.Target);
        if(target==null){Event(Lang.T("起動先が未接続のためスキップ"));return Lang.T("起動先が未接続です。モニターを選び直してください。");}
        if(target.main){Event(Lang.T("モニター ")+Number(target)+Lang.T(" はすでにメインのため切り替え不要"));return Lang.T("起動先はすでにメインモニターです。");}
        primary=all.Single(d=>d.main);
        active=next.Key;seconds=game.Seconds;
        if(Persist)Recovery.Begin(all,target);
        switched=target;
        applying=true;
        original=all;
        try{Apply(all,target);}catch{Event(Lang.T("モニターの切り替えに失敗"));throw;}
        Event(Lang.T("メインモニターを ")+Number(primary)+Lang.T(" から ")+Number(target)+Lang.T(" に変更"));
        applying=false;
        clock=Stopwatch.StartNew();
        probe=new WindowProbe(active,target.name,clock,delegate{});
        return seconds<0?Lang.T("ゲーム終了後に元の画面に戻します。"):seconds==0?Lang.T("全画面表示を確認しています…"):seconds+Lang.T(" 秒後に元の画面に戻します。");
    }
}





