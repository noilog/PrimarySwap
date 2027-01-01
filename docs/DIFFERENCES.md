# PrimarySwap 1.3.3 公開候補 / Release candidate

従来の1.2.2には更新機能がないため、最初の移行は手動です。旧版の設定と履歴は初回起動時に新しい保存先にコピーします。二重起動防止用の識別名は旧版と共通です。1.2.2以前の配布ファイルやリリースを変更する必要はありません。

## 配布形式

- 通常の Build.ps1 は独自版を生成します。自動・手動の更新を無効にして公式版による上書きを防ぎます。
- Build.ps1 -ReleaseChannel は更新機能を有効にし、PrimarySwap-win.zip を作ります。ローカルで生成したものは引き続き独自ビルドです。
- ビルド確認時の配布候補 EXE SHA-256（Roslyn 4.14.0-3.26424.7）
  52C876B9BA3523E25CAE4CE7320E72282127C0678A8756444F6D072C98485F8D
- テストは別ビルドです。画面は架空データで描画し、LogoBuild で本体の図形からアイコンを再生成します。外部フォントファイルの同梱はありません。

## 更新時の確認

noilog/PrimarySwap の所有者IDとリポジトリ名、安定版タグ、固定ファイル名、配布URL、GitHub が返す SHA-256、ZIP直下の3ファイル、アセンブリ名とバージョンを照合します。GitHub 側のダイジェストは独立したコード署名ではありません。更新はローカルの書き込み可能な専用フォルダーで行ってください。

実行中のプロセスが旧ファイルを退避し、子プロセスが起動を通知してから切り替えを確定します。移動失敗や子プロセスの異常終了・タイムアウトには復旧を試みます。電源断や強制終了、ディスク障害では手動復旧が必要な場合があります。ローカルでの確認には GitHub の実配信、実ゲーム、Windowsログイン操作は含みません。

## English

Upgrade manually from 1.2.2. Preferences and history are copied to the PrimarySwap folder on first launch. The default build disables both kinds of checks. The release-channel flag enables updates and produces the three-file distribution. Locally built copies remain custom builds.

Checks include the repository owner ID and name, stable tag, exact asset URL, GitHub digest, ZIP contents, assembly name and version. The digest is not an independent signature. Use a dedicated writable local folder. The previous process waits for startup confirmation and attempts rollback on failure. Power loss, forced termination or disk errors may require manual recovery. Offline tests do not cover live GitHub delivery, real games or Windows sign-in.
