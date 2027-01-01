using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;

static partial class Lang{
    public static bool English;
    static string PathName{get{return Path.Combine(Catalog.Root,"language.txt");}}
    public static void Load(){
        English=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="ja";
        if(File.Exists(PathName)){
            string pref=File.ReadAllText(PathName).Trim();
            if(pref=="ja"||pref=="en")English=pref=="en";
        }
    }
    public static void Save(bool english){
        Directory.CreateDirectory(Catalog.Root);
        File.WriteAllText(PathName,english?"en":"ja");English=english;
    }
    public static string T(string jp){return English?strings[jp]:jp;}
    public static string Switch(string text){
        if(String.IsNullOrEmpty(text))return text; if(English)return strings.ContainsKey(text)?strings[text]:text;
        foreach(var item in strings)if(item.Value==text)return item.Key;
        return text;
    }
    static readonly Dictionary<string,string> strings=new Dictionary<string,string>{
        {"更新を確認","Check for updates"},
        {"ゲームを追加","Add a game"},
        {"クリックして選択","Click to select"},
        {"または .exe / .lnk をドロップ","or drop an .exe or .lnk here"},
        {"起動中のゲームを追加","Add a running game"},
        {"配置図からモニターを選択","Choose a monitor"},
        {"次回から普段どおり起動","Launch as usual next time"},
        {"「＋ 追加」でゲーム本体のウィンドウを選びます。","Click Add and select the game window."},
        {"ゲームを表示したい画面をクリックすると保存されます。","Click a display to save your choice."},
        {"ゲームの起動を検出したら、メイン画面を一時的に変更します。","PrimarySwap briefly changes your primary display."},
        {"起動中のゲームを選択","Select a running game"},
        {"一覧を更新","Refresh"},
        {"ランチャーとゲームの両方がある場合は、プレイ中のゲーム本体を選んでください。","If both the launcher and game appear, select the game window."},
        {"検索","Find"},
        {"ウィンドウ名または exe 名で検索","Search by window title or .exe name"},
        {"ウィンドウ名または exe 名の一部を入力","Type part of a window title or .exe name"},
        {"起動中のアプリ","Running apps"},
        {"一覧にない場合は .exe や .lnk をドロップするか、ファイルから選べます。","Game missing? Drop an .exe or .lnk here, or browse for a file."},
        {"ファイルから選ぶ","Browse files"},
        {"キャンセル","Cancel"},
        {"追加","Add"},
        {"登録済み","Added"},
        {"登録内容を表示","View game"},
        {" 件を表示"," shown"},
        {"ゲームを起動して「一覧を更新」を押してください。","Start the game, then click Refresh."},
        {"一致するアプリがありません。","No matching apps."},
        {"ゲーム本体のウィンドウが見つかりません。ゲームを起動してからお試しください。","Game window not found. Start the game and try again."},
        {"同じゲームに複数のウィンドウがあります。ゲーム名を手入力してください。","Multiple windows found for this game. Enter a name manually."},
        {"    現在のメイン","    Primary"},
        {"画面情報を取得できません。","Unable to read display information."},
        {"メイン画面を確認できません。","Unable to identify the primary display."},
        {"画面位置の設定に失敗しました (","Could not set the display position ("},
        {"メイン画面の切り替えを確認できませんでした。","Unable to confirm the primary display change."},
        {"ゲーム本体の .exe または .exe を指すショートカットを選んでください。","Select the game executable (.exe) or a shortcut that points to it."},
        {"【","["},
        {"】 ","] "},
        {"復元を完了できませんでした。画面構成を確認してください。","Could not restore the primary display. Check your display settings."},
        {"構成が変わったため現在の設定を維持しました。メイン画面を確認してください。","The layout changed. Current settings were kept. Check your primary display."},
        {"メインモニターを ","Primary display: "},
        {" に復元"," restored"},
        {"】 起動を検出","] Launch detected"},
        {"】 別のゲームの切り替えを優先してスキップ","] Skipped while switching displays for another game"},
        {"ゲームの終了を検出","Game closed"},
        {" 秒経過"," s elapsed"},
        {"指定先で全画面表示を2秒間確認","Full screen confirmed for 2 seconds on the selected display"},
        {"全画面表示を確認できず90秒経過","No full screen detected after 90 seconds"},
        {"元のメインモニターに戻しました。","Original primary display restored."},
        {"起動先が未接続のためスキップ","Skipped because the selected display is disconnected"},
        {"起動先が未接続です。モニターを選び直してください。","Display disconnected. Choose another monitor."},
        {"モニター ","Monitor "},
        {" はすでにメインのため切り替え不要"," is already primary. No change needed."},
        {"起動先はすでにメインモニターです。","Selected display is already primary."},
        {"モニターの切り替えに失敗","Could not switch displays"},
        {" から "," → "},
        {" に変更"," (switched)"},
        {"ゲーム終了後に元の画面に戻します。","Restoring the primary display when the game closes."},
        {"全画面表示を確認しています…","Waiting for full screen…"},
        {" 秒後に元の画面に戻します。"," s until the primary display is restored."},
        {"名前を変更","Rename"},
        {"ゲームの設定","Game settings"},
        {"起動中の名前を取得","Use window title"},
        {"登録を削除","Remove game"},
        {"削除","Remove"},
        {"このゲームを一覧から削除しますか？","Remove this game from the list?"},
        {"ゲーム本体は削除されません。","The game will stay installed."},
        {"今後この確認を表示しない","Do not ask again when removing games"},
        {"登録削除の確認を再表示","Ask again before removing games"},
        {"「","Remove “"},
        {"」を一覧から削除しますか？\nゲーム本体は削除されません。","” from the list?\nThis will not uninstall the game."},
        {"ゲーム名","Game name"},
        {"ゲーム名を入力してください。","Enter a game name."},
        {"Enter で保存　Esc でキャンセル","Enter to save · Esc to cancel"},
        {"ゲーム名を保存しました。","Game name saved."},
        {"前回の画面設定を確認してください。","Check the previous display settings first."},
        {"復旧記録を読み取れません。","Cannot read the recovery file. "},
        {"モニター構成が変わりました。現在の設定を維持して前回の復旧記録を破棄しますか？","The display layout changed. Keep current settings and discard the recovery file?"},
        {"画面設定を確認してから再起動してください。","Check your display settings and restart PrimarySwap."},
        {"前回の切り替えが完了していません。メインモニターを ","A previous switch was interrupted. Restore the primary display to "},
        {" に戻しますか？\n「いいえ」で現在の設定を維持し、復旧記録を破棄します。","?\nSelect No to keep the current settings and discard the recovery file."},
        {"モニター構成が変わりました。再起動してください。","Display layout changed. Restart PrimarySwap."},
        {"別のバージョンで自動起動が設定されています。先に旧版で自動起動を解除してください。","Another version is set to run at sign-in. Disable that option in the previous version first."},
        {"監視を一時停止","Pause"},
        {"テーマ  ▾","Theme  ▾"},
        {"テーマを変更","Change theme"},
        {"ゲーム","Games"},
        {"＋ 追加","+ Add"},
        {"　","  ·  "},
        {"　メイン","  · Primary"},
        {"　起動先","  · Target"},
        {"Windows にサインインしたら自動で監視を開始","Start monitoring when I sign in to Windows"},
        {"動作履歴","History"},
        {"バージョン情報","About"},
        {"モニター番号を表示","Identify displays"},
        {"設定を開く","Open settings"},
        {"終了","Exit"},
        {" 起動　監視対象 "," started. Games monitored: "},
        {" 件",""},
        {"未設定","Not set"},
        {"●  監視を一時停止中","●  Paused"},
        {"●  ゲームの追加待ち","●  No games added"},
        {"●  起動先の選択待ち","●  Select a display"},
        {" 件のゲームを監視中"," games monitored"},
        {"監視を再開","Resume"},
        {"元に戻して停止","Restore, pause"},
        {"ゲームを表示する画面を選んでください。","Select the display for this game."},
        {"ゲームの起動先を設定","Choose where games open"},
        {"を映すモニター"," – display"},
        {"毎回メインモニターで開くゲーム向けのツールです。\n起動済みのゲームは移動しません。","For games that always open on the primary display.\nGames already running stay where they are."},
        {"登録後は普段どおりゲームを起動できます。","Launch the game normally after setup."},
        {"起動先を選ぶまで、このゲームは監視しません。","Choose a display to enable monitoring for this game."},
        {"変更は自動で保存されます。","Changes are saved automatically."},
        {"起動先が未接続です。選び直してください。","Display disconnected. Select another."},
        {"画面の復元後にもう一度お試しください。","Try again after the primary display is restored."},
        {"ゲーム本体を選んでください。","Select the game executable."},
        {"すでに登録されています。","Game already added."},
        {"保存しました。監視を再開すると有効になります。","Saved. Resume monitoring to apply."},
        {"保存しました。次回の起動から反映します。","Saved for the next launch."},
        {"別のゲーム本体を選んでください。","Select a different game executable."},
        {"スリープから復帰","Resumed from sleep"},
        {"モニター構成の変更を検出","Display layout changed"},
        {"起動先が未接続","Display disconnected"},
        {"監視エラーで一時停止（","Monitoring paused due to an error ("},
        {"）",")"},
        {" メイン画面を手動で戻してください。"," Restore the primary display manually."},
        {"監視を停止しました","Monitoring stopped"},
        {"PrimarySwap はトレイに常駐しています","PrimarySwap is in the system tray"},
        {"アイコンをダブルクリックすると設定が開きます。終了は右クリックから選べます。","Double-click the tray icon to open settings. Right-click it to exit."},
        {"画面の復元に失敗しました。","Could not restore the primary display. "},
        {"PrimarySwap 終了","PrimarySwap closed"},
        {"名前を変更しない","Do not rename"},
        {"ゲームの例","Example Game"},
        {"追加中","Pending"},
        {"秒","sec"},
        {"起動先・メイン","Target · Primary"},
        {"起動先","Target"},
        {"メイン","Primary"},
        {"履歴をコピー","Copy history"},
        {"履歴をコピーしました。共有する前にゲーム名などをご確認ください。","Copied. Check for game names and other details before sharing."},
        {"履歴はありません。","No history yet."},
        {"ファイルに保存できません。今回の履歴は終了時に失われる場合があります。","Could not save history. Recent entries may be lost when you exit."},
        {"新しい順に最大200件をこのPCに保存します。ゲーム名と操作時刻が含まれます。","Up to 200 entries are stored locally, newest first, including game names and times."},
        {"履歴を消去","Clear history"},
        {"保存された動作履歴をすべて消去しますか？","Clear all saved activity history?"},
        {"閉じる","Close"},
        {"バージョン ","Version "},
        {"毎回メインモニターで開くゲーム向け","For games locked to the primary display"},
        {"ゲームの起動を検出すると、Windows のメインモニターを一時的に変更します。起動済みのゲームは移動しません。","PrimarySwap temporarily changes the primary display when a game starts. It does not move running games."},
        {"動作確認環境　Windows 11","Tested on Windows 11"},
        {"使い方を開く","User guide"},
        {"PrimarySwap.exe と同じフォルダーに README.txt を置いてください。","Place README.txt in the same folder as PrimarySwap.exe."},
        {"ライト","Light"},
        {"ダーク","Dark"},
        {"ミント","Mint"},
        {"サクラ","Sakura"},
        {"トワイライト","Twilight"},
        {"ゲーム本体を選択","Select the game executable"},
        {"ゲーム本体・ショートカット|*.exe;*.lnk","Games and shortcuts|*.exe;*.lnk"},
        {"ゲームを1件ずつ追加してください。","Add one game at a time."},
        {"ゲーム本体","Game executable"},
        {"参照","Browse"},
        {"元のメインモニターに戻すタイミング","Restore the primary display"},
        {"全画面表示を確認したら（推奨）","On full screen (recommended)"},
        {"切り替えてから指定秒数が経過したら","After a delay"},
        {"ゲームを終了したら","When the game closes"},
        {"一覧から削除しますか？ ゲーム本体は残ります。","Remove this entry? This will not uninstall the game."},
        {"保存","Save"},
        {"指定先で全画面相当が2秒継続（初観測 +","Full screen stable for 2 seconds (first seen at +"},
        {"ms）","ms)"},
        {"計測エラー ","Detection error: "},
        {" 位置取得不可"," Position unavailable"},
        {"非表示","Hidden"},
        {"最小化","Minimized"},
        {"表示","Visible"},
        {" 左上("," Top left ("},
        {" 全画面相当"," Full screen"},
        {"列挙失敗","Could not list windows"},
        {"ウィンドウなし","No windows"},
    };
}
partial class PrimarySwap{
    Button language;
    void SwitchLanguage(){
        if(watch.Busy){MessageBox.Show(this,Lang.English?"Try again after the display is restored.":"画面の復元後にもう一度お試しください。","PrimarySwap");return;}
        FinishName(true);
        Lang.Save(!Lang.English);
        foreach(Control c in Controls){
            if(c==language||c==title||c==state||c==note||c==help)continue;
            if(c is Button||c is Label||c==login)c.Text=Lang.Switch(c.Text);
        }
        language.Text=Lang.English?"日本語":"English";
        themeButton.AccessibleName=Lang.T("テーマを変更");
        dropZone.AccessibleName=Lang.T("ゲームを追加");
        foreach(ToolStripItem item in actions.Items)if(!(item is ToolStripSeparator))item.Text=Lang.Switch(item.Text);
        if(tray!=null)foreach(ToolStripItem item in tray.ContextMenuStrip.Items)item.Text=Lang.Switch(item.Text);
        if(nameBox!=null)nameBox.AccessibleName=Lang.T("ゲーム名");
        RefreshUpdateBadge();SelectGame();Invalidate(true);
    }
}
