using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;

[assembly: AssemblyTitle("PrimarySwap")]
[assembly: AssemblyProduct("PrimarySwap")]
[assembly: AssemblyVersion("1.3.5.0")]
[assembly: AssemblyFileVersion("1.3.5.0")]
[assembly: AssemblyInformationalVersion("1.3.5")]

sealed class ActivityLog {
    const int Limit=200;
    readonly string file;
    readonly Queue<string> lines=new Queue<string>();
    public bool Failed{get;private set;}
    public int Revision{get;private set;}
    bool dirty;
    public ActivityLog(string root){
        file=Path.Combine(root,"history.txt");
        try{if(File.Exists(file))foreach(var line in File.ReadLines(file))Push(line);}
        catch(IOException){Failed=true;}catch(UnauthorizedAccessException){Failed=true;}
    }
    void Push(string line){
        lines.Enqueue(line);while(lines.Count>Limit)lines.Dequeue();Revision++;
    }
    public void Add(string message){
        var clean=message.Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
        Push(DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")+"    "+clean);
        dirty=true;
    }
    public string Report(){return string.Join(Environment.NewLine,lines.Reverse());}
    public void Flush(){
        if(!dirty)return;
        dirty=false;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+".tmp";
            File.WriteAllLines(temp,lines);
            if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            Failed=false;
        }catch(IOException){Failed=true;}catch(UnauthorizedAccessException){Failed=true;}
    }
    public void Clear(){
        File.Delete(file+".tmp");File.Delete(file);
        lines.Clear();Revision++;dirty=Failed=false;
    }
}
class HistoryWindow:View{
    readonly Timer timer=new Timer{Interval=500};
    public HistoryWindow(ActivityLog log):base(760,454,Lang.T("動作履歴")){
        L(Lang.T("動作履歴"),22,12,240,40,22,true).BackColor=BackColor;
        var hint=L("",22,55,715,28,14);hint.BackColor=BackColor;hint.ForeColor=Skin.Muted;
        var box=Put(new TextBox{ReadOnly=true,Multiline=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.FixedSingle,AccessibleName=Lang.T("動作履歴")},22,94,716,278,15);
        var copy=B(Lang.T("履歴をコピー"),22,392,147,()=>{Clipboard.SetText(log.Report());hint.Text=Lang.T("履歴をコピーしました。共有する前にゲーム名などをご確認ください。");});
        int last=-1;
        Action refresh=()=>{
            if(last==log.Revision)return;
            last=log.Revision;string text=log.Report();
            copy.Enabled=text.Length!=0;
            box.Text=text.Length==0?Lang.T("履歴はありません。"):text;
            box.Select(0,0);box.ScrollToCaret();
            hint.Text=log.Failed?Lang.T("ファイルに保存できません。今回の履歴は終了時に失われる場合があります。"):Lang.T("新しい順に最大200件をこのPCに保存します。ゲーム名と操作時刻が含まれます。");
        };
        B(Lang.T("履歴を消去"),181,392,136,()=>{
            if(MessageBox.Show(this,Lang.T("保存された動作履歴をすべて消去しますか？"),"PrimarySwap",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){log.Clear();refresh();}
        });
        CancelButton=B(Lang.T("閉じる"),616,392,122,Close,true);
        refresh();timer.Tick+=delegate{refresh();};Shown+=delegate{timer.Start();};
    }
    protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
}
class AboutWindow:View{
    public bool CheckRequested;
    public AboutWindow():this(null){}
    internal AboutWindow(string available):base(558,429,Lang.T("バージョン情報")){
        Put(new Surface(),20,18,518,255);
        Put(new Surface{Logo=true},42,38,52,52);
        L("PrimarySwap",109,34,380,37,23,true);
        L(Lang.T("バージョン ")+Application.ProductVersion+(available==null?"":(Lang.English?"   Update: ":"   更新あり  ")+available),109,71,400,24,14).ForeColor=Skin.Muted;
        L(Lang.T("毎回メインモニターで開くゲーム向け"),42,112,475,33,17,true);
        L(Lang.T("ゲームの起動を検出すると、Windows のメインモニターを一時的に変更します。起動済みのゲームは移動しません。"),42,150,466,63,15);
        L(Lang.T("動作確認環境　Windows 11"),42,221,473,33,14).ForeColor=Skin.Muted;
        var automatic=Put(new SmoothCheckBox{BackColor=Skin.Bg,Text=Lang.English?"Check GitHub at startup and every 24 hours":"起動時と24時間ごとに GitHub で更新を確認",Enabled=Updates.Official,Checked=Updates.Official&&UpdatePrefs.Auto},24,281,510,32,14);
        automatic.CheckedChanged+=delegate{Safe(()=>UpdatePrefs.SetAuto(automatic.Checked));automatic.Checked=UpdatePrefs.Auto;};
        L(!Updates.Official?(Lang.English?"Updates disabled in this custom build.":"独自ビルドでは更新機能は無効です。"):Lang.English?"Downloads start only after approval.":"ダウンロードとインストールには確認が必要です。",25,317,510,24,13).BackColor=Skin.Bg;
        B(Lang.T("更新を確認"),190,365,190,()=>{CheckRequested=true;Close();},true).Enabled=Updates.Official;
        B(Lang.T("使い方を開く"),20,365,159,()=>{
            string path=Path.Combine(Application.StartupPath,"README.txt");
            if(!File.Exists(path))throw new IOException(Lang.T("PrimarySwap.exe と同じフォルダーに README.txt を置いてください。"));
            Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
        });
        CancelButton=B(Lang.T("閉じる"),416,365,122,Close,true);
    }
}
partial class PrimarySwap{
    readonly ActivityLog history=new ActivityLog(Catalog.Root);
    void OpenDetails(bool showHistory){
        if(!Visible)Reveal();
        using(View v=showHistory?(View)new HistoryWindow(history):new AboutWindow(UpdatePrefs.Auto&&noticeGate.Tag!=UpdatePrefs.Skipped?noticeGate.Tag:null)){
            v.ShowDialog(this);
            RefreshUpdateBadge();
            if(v is AboutWindow about&&about.CheckRequested)ManualCheck();
        }
    }
}
