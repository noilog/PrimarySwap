# ビルドとテスト / Build and test

## 日本語

Windows 11 x64、.NET Framework 4.8以降、Windows PowerShell 5.1 または PowerShell 7、Visual Studio 2022 または Build Tools 2022 の「.NET デスクトップ開発」「C++ によるデスクトップ開発」（MSVC x64、Windows SDK）と Visual Studio Installer の vswhereを用意してください。Windows Script Host のショートカット機能を一部テストで使います。NuGet、ネットワークからの依存取得、管理者起動は不要です。

ZIPをローカルに展開し、内容を確認した上で Build.ps1 と同じ場所で実行します。実行ポリシーに関する組織の規則に従ってください。

~~~powershell
.\Build.ps1
.\Test.ps1
Get-FileHash .\artifacts\PrimarySwap.exe -Algorithm SHA256
~~~

vswhere または VSINSTALLDIR から .NET Framework 用 Roslyn csc.exe を探します。検出できないときは開発者用 PowerShell で次のように指定します。Windows付属の旧cscは決定的ビルドに対応しません。

~~~powershell
$csc = Join-Path $env:VSINSTALLDIR 'MSBuild\Current\Bin\Roslyn\csc.exe'
.\Build.ps1 -Compiler $csc
.\Test.ps1 -Compiler $csc
~~~

src/Renderer.cpp を x64 DLL にビルドして EXE に埋め込み、artifacts/PrimarySwap.exe と PrimarySwap-custom.zip を作ります。後者には独自ビルドの説明とライセンスを同梱します。公式版と同じ設定・二重起動防止を使うため、独自版を手動で試す場合は別ユーザーや仮想環境を推奨します。

Test.ps1 は -Test 専用ビルドを作り、artifacts/tests 以下で実行します。日英の画面画像、テストEXE、再生成ICOは公開対象外です。画面変更は模擬し、設定と自動起動リンクは一時ディレクトリを使います。Crash はテスト自身の子プロセスを強制終了させます。実際のモニター変更やサインインは試しません。アイコンのバイト不一致はOSの描画・PNGエンコーダー差も確認してください。

## English

Use Windows 11 x64, .NET Framework 4.8+, Windows PowerShell 5.1 or PowerShell 7, and the .NET and C++ desktop development workloads (MSVC x64, Windows SDK and vswhere) of VS 2022 or Build Tools 2022. Shortcut tests use Windows Script Host. No NuGet restore, network download or administrator privileges are required.

Extract locally, review the scripts and follow your organization’s execution policy. Run the first block above in the project root. If vswhere or VSINSTALLDIR cannot find Roslyn, use the second block in a Developer PowerShell or supply the full path to the .NET Framework Roslyn csc.exe. The legacy Windows compiler lacks deterministic mode.

Build.ps1 selects only listed application files and writes artifacts/PrimarySwap.exe and PrimarySwap-custom.zip. Use a separate account or VM for manual runs because settings and single-instance detection are shared with the official app. Test.ps1 builds separate runners under artifacts/tests. Tests simulate display changes and use temporary settings and shortcuts. Crash deliberately kills its own test child. They do not change real monitors or test actual Windows sign-in. PNG encoding and GDI+ differences may affect the icon check.

Both builds embed the x64 renderer built from src/Renderer.cpp. Use the same MSVC toolset and Windows SDK for reproducibility. Compare EXE hashes with the same compiler and references. ZIP timestamps may differ. See [verification notes](docs/DIFFERENCES.md).

## 更新対応版 / Release channel

通常ビルドは自動・手動更新ともに無効です。公式版で独自の変更を上書きしないためです。配布形式を検証するときは次を使用してください。

~~~powershell
.\Build.ps1 -ReleaseChannel
.\Test.ps1 -ReleaseChannel
~~~

出力は artifacts/PrimarySwap-win.zip です。直下は PrimarySwap.exe、README.txt、利用規約.txt の3件です。タグ vX.Y.Z とアセンブリの版を一致させてください。テストは実際の GitHub に接続せず、一時フォルダーのテスト専用プロセスを使います。独自に作成したビルドの利用条件はこのオプションで変わりません。

Default custom builds disable updating. The commands above enable the release channel and run offline tests. The ZIP must have exactly the three root files listed above. Use a stable vX.Y.Z tag matching the assembly. A local build remains a custom build under LICENSE. Running the release app enables GitHub checks and updating to official binaries may replace your modifications.
