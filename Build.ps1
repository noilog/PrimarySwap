[CmdletBinding()]
param([string]$Compiler,[switch]$Test,[switch]$ReleaseChannel)
$ErrorActionPreference='Stop'
if(!$Compiler){
    $vs=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if(Test-Path -LiteralPath $vs){
        $Compiler=& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
    if(!$Compiler -and $env:VSINSTALLDIR){$Compiler=Join-Path $env:VSINSTALLDIR 'MSBuild\Current\Bin\Roslyn\csc.exe'}
}
if(!$Compiler -or !(Test-Path -LiteralPath $Compiler -PathType Leaf)){
    throw 'Roslyn csc.exe が見つかりません。VS 2022 Build Tools の .NET デスクトップ開発を導入してください。Install VS 2022 .NET desktop build tools or specify -Compiler path\to\Roslyn\csc.exe.'
}
$Compiler=(Get-Item -LiteralPath $Compiler).FullName
Push-Location -LiteralPath $PSScriptRoot
try{
    $out=Join-Path $PSScriptRoot artifacts
    [IO.Directory]::CreateDirectory($out) | Out-Null
    $vs=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $vc=& $vs -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find 'VC\Auxiliary\Build\vcvars64.bat' | Select-Object -First 1
    if(!$vc){throw 'Install VS Desktop development with C++ and the Windows SDK.'}
    & .\src\BuildRenderer.cmd $vc
    if($LASTEXITCODE){throw 'Renderer compilation failed'}
    $files='AddGame Display Engine GameActions Language PrimarySwap Recovery Removal Screens Support Theme Views WindowProbe Updates UpdateUI Migration'.Split(' ') | ForEach-Object {"src\$_.cs"}
    $opts='/r:System.IO.Compression.dll','/r:System.Web.Extensions.dll','/nologo','/optimize+','/debug-','/deterministic+','/codepage:65001','/platform:anycpu','/resource:artifacts\Renderer.dll,PrimarySwap.Renderer','/win32icon:src\PrimarySwap.ico'
    if($ReleaseChannel){$opts+="/define:RELEASE_CHANNEL"}
    if($Test){
        $opts+="/define:UI_TEST"
        [IO.Directory]::CreateDirectory((Join-Path $out tests)) | Out-Null
        $extra='Crash Damage ExitTest Paint97 RenameTest Verify InterfaceTests UpdateTests MigrationTests LogoBuild'.Split(' ') | ForEach-Object {"tests\$_.cs"}
        & $Compiler @opts /target:exe /main:UpdateTests /out:artifacts\tests\PrimarySwap.exe @files @extra
        if($LASTEXITCODE){throw 'Update fixture compilation failed'}
        foreach($name in 'InterfaceTests','Damage','ExitTest','Selection','RenameTest','Verify','Crash','LogoBuild','UpdateTests','MigrationTests'){
            & $Compiler @opts /target:exe "/main:$name" "/out:artifacts\tests\$name.exe" @files @extra
            if($LASTEXITCODE){throw "テストのコンパイル失敗 / Test compilation failed ($name)"}
        }
    }else{
        & $Compiler @opts /target:winexe /main:PrimarySwap /out:artifacts\PrimarySwap.exe @files
        if($LASTEXITCODE){throw 'ビルド失敗 / Build failed. Check Roslyn and .NET Framework references.'}
        $zip=Join-Path $out $(if($ReleaseChannel){'PrimarySwap-win.zip'}else{'PrimarySwap-custom.zip'})
        $items=@('PrimarySwap.exe')
        $docs=@('docs\README.txt','docs\利用規約.txt')
        if(!$ReleaseChannel){$docs+=@('LICENSE','docs\CUSTOM.txt')}
        foreach($doc in $docs){
            Copy-Item -LiteralPath $doc -Destination $out -Force
            $items+=Split-Path $doc -Leaf
        }
        Push-Location -LiteralPath $out
        try{Compress-Archive -LiteralPath $items -DestinationPath $zip -Force;Get-FileHash -LiteralPath PrimarySwap.exe -Algorithm SHA256}finally{Pop-Location}
    }
}finally{Pop-Location}
