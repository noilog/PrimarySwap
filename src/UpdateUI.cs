using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

static class UpdatePrefs {
    static string Off=>Path.Combine(Catalog.Root,"updates-off.txt");
    static string SkipFile=>Path.Combine(Catalog.Root,"skip-update.txt");
    internal static bool Auto=>!File.Exists(Off);
    internal static string Skipped {
        get{try{return File.ReadAllText(SkipFile).Trim();}catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}}
    }
    internal static void SetAuto(bool enabled){
        Directory.CreateDirectory(Catalog.Root);
        if(enabled)File.Delete(Off);else File.WriteAllText(Off,"off");
    }
    internal static void Skip(string tag){Directory.CreateDirectory(Catalog.Root);File.WriteAllText(SkipFile,tag);}
}

sealed class UpdateOffer:View {
    internal UpdateOffer(Version version):base(524,282,Lang.T("更新を確認")){
        bool en=Lang.English;
        Put(new Surface(),18,16,488,184);
        L(en?"A PrimarySwap update is available":"PrimarySwap の新しいバージョンがあります",36,29,451,34,18,true);
        L((en?"Current version   ":"現在のバージョン　")+Updates.Current,36,72,450,26,15);
        L((en?"New version       ":"最新のバージョン　")+version,36,103,450,26,15,true).ForeColor=Skin.Accent;
        L(en?"Download from GitHub and restart PrimarySwap. Monitoring will pause briefly.":"GitHub から取得し、再起動します。\n再起動中は監視が一時停止します。",36,138,450,52,14);
        B(en?"Skip this version":"このバージョンをスキップ",18,221,211,()=>DialogResult=DialogResult.Ignore);
        CancelButton=B(en?"Later":"あとで",239,221,98,()=>DialogResult=DialogResult.Cancel);
        B(en?"Update now":"今すぐ更新",347,221,158,()=>DialogResult=DialogResult.Yes,true);
    }
}

partial class WindowProbe {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
    internal static bool Fullscreen(){
        var w=GetForegroundWindow();
        if(w==IntPtr.Zero||w==GetShellWindow()||w==GetDesktopWindow()||IsIconic(w))return false;
        if(!GetWindowRect(w,out var rect))return false;
        var b=Screen.FromHandle(w).Bounds;
        return rect.left<=b.Left+1&&rect.top<=b.Top+1&&rect.right>=b.Right-1&&rect.bottom>=b.Bottom-1;
    }
}

partial class PrimarySwap {
    Timer updateTimer;
    DateTime nextCheck;
    bool checking,downloading,installed,showingOffer,announced;
    Updates.Candidate offer;
    static string U(string jp,string en)=>Lang.English?en:jp;
    bool Live=>!quit&&!Disposing&&!IsDisposed&&IsHandleCreated;
    void SetupUpdates(){
        nextCheck=DateTime.UtcNow.AddSeconds(15);
        updateTimer=new Timer{Interval=5000};
        updateTimer.Tick+=delegate{
            if(!Live||!Updates.Official||checking||downloading||showingOffer||asleep)return;
            if(!UpdatePrefs.Auto){offer=null;return;}
            if(DateTime.UtcNow>=nextCheck){CheckOnline(false);return;}
            if(offer==null||announced||!Enabled||!Quiet())return;
            announced=true;
            if(Visible&&ContainsFocus)OpenOffer();
            else tray.ShowBalloonTip(8000,"PrimarySwap "+offer.Version,
                U("更新があります。クリックすると詳細を表示します。","Update available. Click to review."),ToolTipIcon.Info);
        };
        updateTimer.Start();
    }
    internal static bool SafeToOffer(bool switching,bool suspended,bool recovery,bool activeGame,bool fullscreen){
        return !(switching||suspended||recovery||activeGame||fullscreen);
    }
    bool Quiet(){
        try{
            return SafeToOffer(inTick||watch.Busy,asleep||changed||resumed,
                File.Exists(Path.Combine(Catalog.Root,"pending-v09.txt")),Processes.Scan(configured).Count!=0,WindowProbe.Fullscreen());
        }
        catch{return false;}
    }
    void Info(string text){
        if(!Live)return;
        if(Visible)MessageBox.Show(this,text,"PrimarySwap",MessageBoxButtons.OK,MessageBoxIcon.Information);
        else MessageBox.Show(text,"PrimarySwap",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    // Older updaters always passed --tray, even for an open window.
    internal static bool StartHidden(string[] args,Guid handoff){
        return handoff==Guid.Empty?args.Contains("--tray"):args.Contains("--keep-tray");
    }
    internal static string RestartMode(bool visible,bool paused){
        return (visible?"--show":"--tray --keep-tray")+(paused?" --paused":"");
    }
    Label updateNotice;
    Timer noticeTimer;
    void Notice(string text){
        if(updateNotice==null){
            if(text==null)return;
            updateNotice=L("",26,432,394,40,15,true);
            updateNotice.TextAlign=ContentAlignment.MiddleCenter;
        }
        updateNotice.Text=text;
        updateNotice.Visible=text!=null;
        if(text!=null){
            updateNotice.BackColor=Skin.Tint;
            updateNotice.ForeColor=Skin.Accent;
            updateNotice.BringToFront();
            updateNotice.Refresh();
        }
    }
    void UpdateComplete(bool hidden){
        string message=U("バージョン "+Updates.Current+" に更新しました","Updated to version "+Updates.Current);
        if(hidden){tray.ShowBalloonTip(5000,"PrimarySwap",message,ToolTipIcon.Info);return;}
        Notice(message);
        noticeTimer=new Timer{Interval=5000};
        noticeTimer.Tick+=delegate{noticeTimer.Stop();Notice(null);};
        noticeTimer.Start();
        Activate();
    }
    void ProgressText(string message){
        if(!Live)return;
        if(downloading)Notice(message);
        Text=message==null?"PrimarySwap "+Updates.Current:"PrimarySwap · "+message;
        if(tray!=null)tray.Text=message==null?"PrimarySwap  "+state.Text:"PrimarySwap · "+message;
    }
    void ManualCheck(){
        if(!Live||!Enabled)return;
        if(checking||downloading){Info(U("更新処理中です。","An update operation is in progress."));return;}
        if(!Updates.Official){Info(U("独自ビルドでは更新機能を無効にしています。","Updates are disabled in custom builds."));return;}
        CheckOnline(true);
    }
    async void CheckOnline(bool manual){
        checking=true;
        string progress=U("更新を確認中…","Checking for updates…");
        if(manual)ProgressText(progress);
        try{
            var item=await Task.Run(()=>Updates.Latest());
            if(!Live||(!manual&&!UpdatePrefs.Auto))return;
            if(manual)ProgressText(null);
            offer=Updates.Notify(item,manual,UpdatePrefs.Auto,UpdatePrefs.Skipped)?item:null;
            announced=false;
            if(manual){
                if(offer==null)Info(U("最新バージョンです。","PrimarySwap is up to date."));
                else OpenOffer();
            }
        }catch(Exception){
            if(manual)ProgressText(null);
            if(manual&&Live)Info(U("更新を確認できませんでした。接続と GitHub の配布状況をご確認ください。","Could not check for updates. Check your connection and the GitHub release."));
        }finally{if(manual&&!downloading)ProgressText(null);checking=false;nextCheck=DateTime.UtcNow.AddHours(24);}
    }
    async void OpenOffer(){
        if(!Live||offer==null||showingOffer||downloading||!Enabled)return;
        if(!Quiet()){
            announced=false;
            Info(U("ゲームまたは全画面表示を終了し、画面の復元後に再度お試しください。","Close games and full-screen apps and wait for display restoration before retrying."));
            return;
        }
        var item=offer;
        showingOffer=true;
        try{
            DialogResult choice;
            using(var dialog=new UpdateOffer(item.Version)){
                if(!Visible)dialog.StartPosition=FormStartPosition.CenterScreen;
                choice=Visible?dialog.ShowDialog(this):dialog.ShowDialog();
            }
            offer=null;
            if(choice==DialogResult.Ignore){UpdatePrefs.Skip(item.Tag);return;}
            if(choice!=DialogResult.Yes||!Live)return;
            if(!Quiet()){Info(U("ゲームまたは画面切り替えを検出したため更新を中止しました。","Update cancelled because the display or game state changed."));return;}
            downloading=true;
            ProgressText(U("更新をダウンロード中…","Downloading update…"));
            string dir=await Task.Run(()=>Updates.Download(item));
            ProgressText(null);
            if(!Live||!Quiet()){
                Updates.Clean(dir);
                if(Live)Info(U("ゲーム開始または画面変更のため更新を中止しました。","Update cancelled because a game started or the display changed."));
                return;
            }
            ProgressText(U("更新しています…","Installing update…"));
            InstallReady(dir);
        }catch(Updates.RestoreFailedException e){
            Info(U("自動復旧できませんでした。終了後、次のフォルダーの .previous ファイルを確認してください。\n","Automatic recovery failed. Exit and check .previous files in:\n")+e.Message);
        }catch(Exception){
            Info(U("更新できませんでした。現在のバージョンを引き続き使用します。","Update failed. Continuing with the current version."));
        }finally{if(downloading)ProgressText(null);downloading=false;showingOffer=false;}
    }
    void InstallReady(string dir){
        var exe=Application.ExecutablePath;
        timer.Stop();
        try{
            var id=Guid.ParseExact(Path.GetFileName(dir).Substring(".psupdate-".Length),"N");
            Updates.Install(dir,exe,()=>Updates.StartVerified(exe,id,30000,RestartMode(Visible,paused)));
        }catch(Updates.RestoreFailedException){throw;}
        catch{Updates.Clean(dir);throw;}
        finally{if(Live)timer.Start();}
        installed=true;quit=true;Close();
    }
}
