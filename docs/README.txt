PrimarySwap 1.3.5   |   Windows 11   |   日本語・English
English guide below. Search for [English].


毎回メイン画面で開くゲームを、別のモニターで起動したいときに
────────────────────────────────
ゲームの起動を検出すると、指定した画面を一時的に Windows のメイン画面にします。
標準設定ではゲームがその画面で全画面表示になったことを確認してから、元のメイン画面に戻します。
切り替えは Windows 全体に影響します。画面のちらつきや、他のウィンドウの位置が変わることがあります。

ゲーム内で表示先を保存できる場合は、まずゲーム側の設定をお使いください。
起動済みのウィンドウは移動できません。検出前に表示先が決まるゲームには効果がありません。
開発時に動作を確認した例　白銀の城・鳴潮（すべての環境やゲームの更新後の動作を保証するものではありません）

初めて使うとき
1. ZIP を展開し、README.txt と同じ場所にある PrimarySwap.exe を実行します。
2. 普段どおりにゲームを起動します。「＋ 追加」でランチャーではなくゲーム本体を選び、「追加」を押します。
3. 右の配置図でゲームを映すモニターを選びます。迷ったら「モニター番号を表示」で確認できます。
4. ゲームを終了し、いつものランチャーなどから再び起動します。次回からもそのまま起動できます。
   PrimarySwap は × でトレイに入ります。監視を続けるにはトレイの「終了」を押さないでください。

元のメイン画面に戻らないとき
ゲームを終了し、PrimarySwap が異常終了していたら再起動して復旧の確認に従ってください。
手動で戻すには、Windows の「設定」→「システム」→「ディスプレイ」で元の画面を選び、
「マルチ ディスプレイ」の「これをメイン ディスプレイにする」をオンにします。

公式配布用ビルドは起動約15秒後と以降24時間ごとに GitHub で正式版を確認します。「バージョン情報」で自動確認をオフにできます。手動確認は同じ画面またはトレイの「更新を確認」から行えます。登録ゲームや全画面表示を検出中は自動通知を保留し、解除後60秒間待機します。保留状態は再起動後も引き継ぎます。自動通知は各版につき1回です。設定画面では「更新あり」から確認できます。「あとで」は画面を閉じ、「このバージョンをスキップ」はその版の自動案内を止めます。

「今すぐ更新」を押したときだけ ZIP を取得し、検証後に再起動します。メイン画面を開いていた場合は画面に更新後のバージョンを5秒間表示し、トレイ常駐中は通知でお知らせします。ゲームや全画面アプリの使用中も手動更新できます。元のメインモニターへの復元待ちの場合は、確認に同意すると復元してから更新します。ゲームの表示が変わる場合があります。復元に失敗した場合は更新を中止します。再起動中は監視が一時停止します。更新に失敗した場合は旧版への復旧を試みます。作業中は電源を切らないでください。自動復旧できなかった場合はアプリを終了し、表示された退避先の .previous ファイルを保全して、公式ZIPを別フォルダーに展開してください。

1.2.2 以前から移行するとき・手動で更新する場合
トレイから旧版を終了し、新版を別フォルダーに展開して起動します。
初回起動時に %LOCALAPPDATA%\ScreenLaunch からゲーム登録、設定、履歴をコピーします。移行先にあるファイルは上書きしません。自動起動の設定も引き継ぎます。旧フォルダーは残りますが、以後は新版で設定してください。

元に戻すタイミング
ゲームを右クリックし「ゲームの設定」で選びます。
・全画面表示を確認したら（推奨）　指定画面での全画面表示が2秒続くと復元します。最長90秒です。
・切り替えてから指定秒数が経過したら　1～600秒。起動が遅いゲームで短く設定すると、元の画面で開くことがあります。
・ゲームを終了したら　プレイ中は指定先が Windows のメイン画面になります。
いずれもゲームの終了を検出すると復元を試みます。

登録方法の補足
一覧にない場合は「ファイルから選ぶ」か、メイン画面または追加画面に .exe / .lnk を1つドロップしてください。
.lnk は直接 .exe を指すものに対応します。リンクの引数は使いません。Steam の .url は対象外です。
ランチャーを選ぶとランチャーを監視します。ゲーム本体の登録をおすすめします。
名前、ゲーム本体、復元方法の変更と登録削除は「ゲームの設定」から行えます。
起動中の一覧から新規追加すると、選んだウィンドウのタイトルを優先して保存します。ファイル選択やドロップの場合は exe の製品名などを使います。
既存の登録名はそのままです。ゲームを起動し、「ゲームの設定」→「起動中の名前を取得」で名前を確認して「保存」を押すと更新できます。
ウィンドウ名が英語や開発名の場合、日本語には変換しません。必要に応じて手入力してください。

登録済みゲームの操作
一覧でゲームをダブルクリックするか、選択して F2 を押すと名前を編集できます。
Enter で保存、Esc でキャンセルします。別の入力欄や行に移ると、空欄でなければ保存します。
右クリックで「名前を変更」「ゲームの設定」「起動中の名前を取得」「登録を削除」を選べます。
右クリックから取得した名前も Enter で保存、Esc でキャンセルできます。登録を削除してもゲーム本体は残ります。
「今後この確認を表示しない」にチェックして削除すると、次回からすべてのゲームで登録削除の確認を省略します。
確認を戻すには、ゲームまたはトレイアイコンを右クリックし「登録削除の確認を再表示」を選びます。

常駐と終了
起動と同時に起動先を設定済みのゲームを監視します。× でトレイに格納し、アイコンのダブルクリックで再表示します。
起動後、最初に × を押したときにトレイでの操作方法を通知します。Windows の設定によっては通知が表示されません。終了はトレイアイコンを右クリックして「終了」。自動起動は任意です。exe を移動・削除する前に設定を解除してください。
保存先　%LOCALAPPDATA%\PrimarySwap\games.xml
自動起動　ユーザーのスタートアップフォルダー内 PrimarySwap.lnk

動作と制限
約100ミリ秒ごとに登録したゲームをまとめて探します。実行パスを取得できない場合は登録が一意の exe 名で照合します。
新しく追加したゲームは「未設定」です。配置図で起動先を選ぶまで監視しません。切り替え時には画面が一時的にちらつく場合があります。
標準では指定先で全画面表示が2秒続いたとき、ゲーム終了時、または90秒経過時に元に戻します。
監視開始時に起動済みのゲームには適用しません。同時に切り替えられるのは1件で、復元待ち中の別ゲームはスキップします。
ウィンドウの移動機能はありません。ゲームによってはモニターを変更できません。
モニターの着脱後は設定画面で起動先を再確認してください。復元できない場合は Windows のディスプレイ設定で戻してください。
配布版は PrimarySwap.exe と README.txt の2ファイルです。両方を同じフォルダーに保存してください。

異常終了からの復旧
切り替え直前に元の画面番号と切り替え先、画面配置を pending-v09.txt に記録します。
強制終了した場合は次回 PrimarySwap 起動時に復旧を確認します。強制終了直後の自動復旧は行いません。
構成が変わっている場合は古い配置を適用しません。現在のメイン画面を Windows の設定で確認してください。
同じ画面番号・配置・解像度の別の機器への交換は判別できません。
スリープ復帰通知を受けると、切り替え中なら復元を試み、起動済みのゲームを監視対象から次回起動まで除外します。

テーマ
右上の「テーマ」またはトレイの右クリックメニューから変更できます。初期設定はライトです。
ライト、ダーク、ミント、サクラ、トワイライトの5種類。選択内容は設定フォルダー内の theme.txt に保存されます。
監視の一時停止中はトレイアイコンにオレンジの印が付きます。Windows標準のダイアログはOSの表示に従います。

「モニター番号を表示」を押すと、各画面の中央に番号を2.5秒間表示します。未登録のときは使い方が表示されます。登録後に配置図にマウスを合わせるとモニター番号と解像度を確認できます。

動作履歴
画面下部の「動作履歴」またはトレイアイコンの右クリックメニューから確認できます。
起動検出、モニターの変更・復元、切り替えなかった理由、監視の一時停止などを記録します。
「起動を検出」はプロセスを検出した時刻です。ゲームが指定先に表示されたことを保証するものではありません。
「指定先で全画面表示を2秒間確認」はゲームのウィンドウが指定画面とほぼ同じ位置・大きさで2秒間続いたことを示します。
履歴はこのPCの %LOCALAPPDATA%\PrimarySwap\history.txt に最大200件保存します。外部には送信しません。
「履歴をコピー」で表示中の履歴をまとめてコピーできます。共有前に登録名と日時をご確認ください。
「履歴を消去」は保存済みの履歴を削除します。監視は継続し、新しい動作は再び記録されます。

バージョン情報
画面下部またはトレイアイコンの右クリックメニューで「バージョン情報」を開きます。
「使い方を開く」でこのファイルを表示します。

アンインストール
自動起動を解除し、トレイアイコンから終了した後に配布ファイルを削除します。
ゲームの登録や履歴も不要な場合は %LOCALAPPDATA%\PrimarySwap と旧フォルダー %LOCALAPPDATA%\ScreenLaunch の内容を確認し、不要なファイルを削除してください。

表示言語
初回は Windows の表示言語が日本語なら日本語、それ以外は英語です。上部の English または 日本語 ボタンで切り替えられます。
選択は %LOCALAPPDATA%\PrimarySwap\language.txt に保存されます。登録名や記録済みの履歴は翻訳しません。

設定の破損
破損した登録ファイルや復旧記録は、確認後に同じフォルダーに .bak として退避します。
登録を退避すると一覧は空になります。復旧記録を退避した場合は Windows のメイン画面を確認してください。
「いいえ」を選ぶと対象ファイルを変更せずに終了します。

主な更新履歴
1.3.5   ゲーム中の手動更新に対応。自動通知はプレイ終了後まで保留
1.3.4   DirectWrite で文字の読みやすさを改善。チェック欄の背景色を修正
1.3.3   更新後にメイン画面を再表示し、更新完了とバージョンをお知らせ
1.3.2   画面の配色と配置を維持し、一覧やボタンなどの文字を滑らかに表示
1.3.1   保存先と自動起動名を PrimarySwap に統一。旧設定を自動移行
1.3.0   GitHub の更新確認、承認後の更新と復旧を追加
1.2.2   登録データの検証と破損ファイルの退避を追加
1.2.1   アプリアイコンを変更
1.2.0   ScreenLaunch から PrimarySwap に改名
1.1.1   登録削除の確認を省略する設定を追加
1.1.0   英語表示に対応

ご利用上の注意
すべてのゲームやディスプレイ構成での動作を保証するものではありません。
初回は作業中のファイルを保存し、元のメイン画面を確認してからお試しください。

[English]
PrimarySwap 1.3.5 for Windows 11

What it does
PrimarySwap helps with games that always open on the Windows primary display.
When the game starts, PrimarySwap temporarily makes the selected monitor primary.
It restores the original primary display after launch. This affects Windows as a whole. Displays may flicker and other windows may move.
It does not move a running game. Games that save their own display choice may ignore this change.
If a game selects its display before detection, switching may be too late.

Release-channel builds check GitHub about 15 seconds after startup and every 24 hours. Turn off automatic checks in About. Use Check for updates in About or the tray menu for a manual check. Automatic notices wait for 60 quiet seconds after registered games or full-screen activity. Pending notices survive restarts. Each release is announced once and remains accessible via Update ready. Later dismisses the dialog. Skip this version hides automatic notices for that release.

Only Update now downloads the ZIP. Manual updates are available during games and full-screen activity. If a display change is pending, confirm to restore the primary monitor first. This may affect the game display. A failed restoration cancels the update. Monitoring pauses briefly during restart. An open window returns with the new version shown for five seconds. Tray updates show a notification instead. The app attempts rollback if installation or startup fails. Do not power off during installation. If recovery fails, exit, preserve the .previous backups in the indicated folder and extract a fresh official ZIP elsewhere.

Getting started
1. Extract PrimarySwap.exe and README.txt into the same folder and run PrimarySwap.exe.
   For manual upgrades, exit the old version from the tray before running the new one.
   First launch imports settings and history from %LOCALAPPDATA%\ScreenLaunch and migrates startup. Old data remains. Existing destination files take priority.
2. Start the game as usual. In PrimarySwap, click Add and select the game window.
   If both the launcher and game appear, select the game. Search by title or executable name.
   You can also browse for or drop a single .exe or .lnk file. A shortcut must point directly
   to an .exe. Arguments are ignored. Steam .url shortcuts are not supported.
3. Click the monitor you want to use. Identify displays shows each number for 2.5 seconds.
   Games marked Not set are not monitored. Your selection is saved automatically.
4. Close and reopen the game normally. The change applies on the next launch.

Language and appearance
On first use, Japanese is selected for Japanese Windows display languages and English otherwise.
Click English or 日本語 at the top to switch. Your choice is saved in language.txt.
Existing game names and past history entries stay in their original language.
Windows dialogs and system error messages may use the Windows language.
Use Theme to change colors. Orange indicates a pause.

Managing games
Double-click a game or press F2 to rename it. Press Enter to save or Esc to cancel.
Leaving the field saves a nonempty name. Right-click for rename, settings, window title or removal.
Use window title reads the title of a running game. Removing an entry does not uninstall the game.
Select “Do not ask again when removing games” and confirm removal to skip future prompts for all games.
To restore prompts, right-click a game or the tray icon and select “Ask again before removing games”.
Game settings lets you change the executable or when the primary display is restored.
By default the game window must cover the chosen display for two seconds.
The original primary display is also restored if the game closes or after 90 seconds in this mode.
Other options restore after 1–600 seconds or when the game closes. A short delay may restore too early.

Monitoring
PrimarySwap checks configured games roughly every 100 ms. If the process path is unavailable,
a unique executable name can be used instead. Games already running when monitoring begins are skipped.
Only one switch can be active at a time. Other games started during a switch are skipped.
Closing the window keeps PrimarySwap in the system tray. Double-click the tray icon to reopen.
Right-click and choose Exit to quit. Automatic startup at sign-in is optional.
Turn it off before moving or deleting the executable. The startup shortcut is PrimarySwap.lnk.

Recovery
Check your assignments after changing your monitor layout. After an unexpected shutdown,
PrimarySwap may ask about recovery on the next launch. It does not restore immediately after a crash.
It avoids applying the saved layout if the monitor arrangement changed. Displays with identical
numbers, positions and resolutions may be indistinguishable. After sleep, it attempts to restore
an active switch and skips games already running until their next launch.
If recovery fails, open Settings > System > Display, select your original monitor and check Make this my main display under Multiple displays.

History and local data
Open History from the main window or tray menu. The newest 200 events are saved locally,
including times and game names. Launch detection alone does not confirm where a game appeared.
Review names and timestamps before sharing copied history. Clear history removes stored entries.
Monitoring continues to log new events. PrimarySwap does not upload your history.
Settings are in %LOCALAPPDATA%\PrimarySwap (games.xml, theme.txt, language.txt,
history.txt and pending-v09.txt during display switching).
About shows the version. User guide opens this file.

Uninstall
Disable automatic startup, exit via the tray, then delete the extracted files.
If you no longer need your settings or history, review both the current and legacy data folders and remove unwanted files.

Damaged settings
You can archive a damaged game list or recovery record as a .bak file in the same folder.
Archiving the list starts an empty list. After archiving a recovery record, check Windows display settings.
Choose No to exit without modifying the affected file.

Release highlights
1.3.5   Allow manual updates during games and defer automatic notices
1.3.4   Improve text rendering with DirectWrite and fix checkbox backgrounds
1.3.3   Restore the open window and show the installed version after updating
1.3.2   Smooth text in lists, buttons and dialogs while preserving colors and layout
1.3.1   Migrate settings and startup shortcut to PrimarySwap
1.3.0   GitHub checks, approved updates and rollback
1.2.2   Validate game settings and offer to archive damaged files
1.2.1   New application icon
1.2.0   Renamed ScreenLaunch to PrimarySwap
1.1.1   Optional removal prompts
1.1.0   English interface

Usage notes
Compatibility varies by game and display configuration. Save your work and note which display is primary before your first test.
