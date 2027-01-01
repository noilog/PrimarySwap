# 通信と保存データ / Privacy

## 通信の範囲

[更新処理](src/Updates.cs) と [通知・設定](src/UpdateUI.cs) は、公式配布用ビルドで起動約15秒後と以降24時間ごと（保留中の更新確認に失敗した場合は15分後に再試行）、または手動操作時に api.github.com に接続します。対象は noilog/PrimarySwap の所有者情報と最新の正式リリースです。「バージョン情報」で自動確認をオフにできます。実行中の通信は完了する場合があります。通常の独自ビルドは更新機能が無効です。

利用者が「今すぐ更新」を選んだ場合に限り github.com から ZIP を取得します。HTTPS の転送先は GitHub の上記ホスト、release-assets.githubusercontent.com、objects.githubusercontent.com に限定します。接続先には送信元IP、確認対象、時刻、User-Agent に含まれる PrimarySwap のバージョンなどが伝わります。認証トークン、ゲーム登録、履歴、ウィンドウ名、モニター情報は送信しません。解析・広告・クラッシュ報告機能はありません。

アプリの隣に一時的に .psupdate- で始まるフォルダーを作り、検証したファイルと旧ファイルを保管します。失敗時には退避ファイルが残る場合があります。SHA-256 は GitHub 配布情報との整合性検査です。独立した発行者署名ではありません。

これはコードと参照先の静的確認に基づきます。OSを含む全通信を測定した結果ではありません。共有フォルダー上のファイルやリンクの解決、アイコンや製品情報の参照時に、Windowsが共有先と通信し、接続元・認証関連情報やパスが相手に伝わる可能性があります。ローカルの信頼できるファイルを指定してください。ブラウザー、Windowsの保護機能、クラウド同期やクリップボード同期は個別の設定に従います。

## いつ、何を参照するか

- [Engine.cs](src/Engine.cs) と [PrimarySwap.cs](src/PrimarySwap.cs) — 監視中はプロセス名とIDを列挙し、名前が一致したものの実行パスを照会します。照会できない場合は登録内で一意の実行ファイル名を使うため、同名アプリを誤検出する可能性があります。ゲームのメモリを読み書きする機能はありません。
- [AddGame.cs](src/AddGame.cs) — 追加画面や名前取得の際に他のアプリを含むウィンドウタイトル、実行パス、アイコンを参照します。選択したタイトルには利用者名や文書名が含まれる場合があります。保存する登録名を確認してください。
- [WindowProbe.cs](src/WindowProbe.cs) はウィンドウの位置・大きさと表示先を照合します。画面の画素を取得して判定する仕組みではありません。
- [Display.cs](src/Display.cs) と [Recovery.cs](src/Recovery.cs) はWindowsの画面構成を取得し、ChangeDisplaySettingsEx でユーザーの表示設定を変更・復元します。強制終了後は手動復元が必要になることがあります。
- 通常は現在のユーザー権限で動作します。自動起動を選ぶと WScript.Shell を通じてユーザーのスタートアップに PrimarySwap.lnk を作成します。無効化すると自分のショートカットを削除します。

## ローカル保存

描画用DLLはEXEに内蔵し、起動時に Renderer サブフォルダーに保存します。描画キャッシュはメモリ内のみです。保存先は %LOCALAPPDATA%\PrimarySwap です。初回起動時に旧フォルダー %LOCALAPPDATA%\ScreenLaunch から設定と履歴をコピーします。旧データは残ります。旧自動起動リンク ScreenLaunch-Watch.lnk は新しいリンクの確認後に削除します。アプリ独自の暗号化はありません。

| ファイル | 内容 |
|---|---|
| games.xml | 登録名、実行パス、画面、復元方式と秒数 |
| pending-v09.txt | 切り替え前後の画面名と相対配置・解像度。通常は復元時に削除 |
| history.txt | 日時、ゲーム名、切り替え結果など。直近200件まで |
| update-notice.txt | 更新の版番号と通知の保留・通知済み状態 |
| updates-off.txt / skip-update.txt | 自動確認の停止、スキップ対象のタグ |
| language.txt / theme.txt | 言語とテーマ |
| skip-remove-confirmation.txt | 登録削除の確認省略 |
| .migration-v131 | 初回の移行が完了したことを示す空ファイル |
| *.tmp / *.bak | 書き込み用の一時データと破損時の退避データ |

[Support.cs](src/Support.cs) の履歴コピーは利用者の操作時にクリップボードへ書き込みます。履歴は消去後も新しく記録されます。登録を消しても過去の履歴は別に残ります。設定をすべて削除する場合は復元完了後に自動起動を解除して終了し、新旧両方の保存先を確認してください。画像やログを公開する前に個人名、パス、ゲーム名、日時を伏せてください。

## English

Release-channel builds query api.github.com for noilog/PrimarySwap ownership and latest release details about 15 seconds after launch, every 24 hours (retrying after 15 minutes if a pending release check fails) and on manual checks. Turn off automatic checks in About. In-flight requests may finish. Default custom builds disable updates. Only approval downloads the asset from github.com. Allowed HTTPS redirect hosts also include release-assets.githubusercontent.com and objects.githubusercontent.com. Requests expose the client IP, request time, resource and app version, without account tokens, game details, history or display data. No analytics, ads or crash reporting are implemented. The update tag and pending or sent status are stored in update-notice.txt. Update preferences are stored in updates-off.txt and skip-update.txt. A temporary .psupdate- directory next to the executable holds staged files and backups. GitHub digest checks do not constitute an independent publisher signature. The roughly 100 ms poll is local. No packet capture was performed. Following a link, resolving a network shortcut, reading a shared executable or loading its metadata or icon can cause Windows or your browser to contact another system. Shared paths may expose client, authentication or path information. Use trusted local files. OS security checks and clipboard/cloud sync are controlled separately.

Engine and PrimarySwap enumerate process IDs and names and query matching paths. A unique registered executable name is a fallback if path lookup fails, so names can collide. AddGame reads window titles, paths and icons when listing windows or retrieving a title. Review the selected name for personal information. WindowProbe checks bounds, not pixels. Display and Recovery change Windows display settings for the current user. Recovery may require manual intervention. Elevation is normally unnecessary. Optional startup uses WScript.Shell to create or remove PrimarySwap.lnk in the user Startup folder.

The embedded rendering DLL is extracted to the Renderer subfolder. Rendered text is cached only in memory. The files listed above are stored without app-level encryption under %LOCALAPPDATA%\PrimarySwap. First launch imports settings and history from %LOCALAPPDATA%\ScreenLaunch and records completion in .migration-v131. Old data remains there. The legacy startup link is removed only after checking the new one. They contain game names, paths, monitor choices, restore options, pending layout data, the latest 200 activity events, preferences, temporary files and backups. History is copied to the clipboard only on request. Removing a registration does not erase history. Clear history separately. New events will still be recorded. After restoration, disable startup and quit before removing local data. Redact names, paths and timestamps before sharing.
