param([string]$Compiler,[switch]$ReleaseChannel)
$ErrorActionPreference='Stop'
& "$PSScriptRoot\Build.ps1" -Test -ReleaseChannel:$ReleaseChannel -Compiler $Compiler
$base=Join-Path $PSScriptRoot 'artifacts\tests'
function Invoke-Check([string]$Name,[string]$Language){
    $dir=Join-Path $base "$Name-$Language"
    [IO.Directory]::CreateDirectory($dir) | Out-Null
    Push-Location -LiteralPath $dir
    try{
        $exe=Join-Path $base "$Name.exe"
        if($Language -eq 'en'){& $exe --en}else{& $exe}
        if($LASTEXITCODE){throw "テスト失敗 / Failed $Name $Language ($LASTEXITCODE)"}
        Write-Output "PASS $Name $Language"
    }finally{Pop-Location}
}
Invoke-Check InterfaceTests ja
Invoke-Check InterfaceTests en
foreach($n in 'Damage','ExitTest','Selection','RenameTest','Verify','Crash','LogoBuild','UpdateTests','MigrationTests'){Invoke-Check $n local}
$icon=Join-Path $base 'LogoBuild-local\PrimarySwap.ico'
if((Get-FileHash -LiteralPath $icon).Hash -ne (Get-FileHash -LiteralPath "$PSScriptRoot\src\PrimarySwap.ico").Hash){throw 'アイコン不一致 / Icon bytes differ. Check GDI+ and PNG encoder versions.'}
Write-Output 'PASS icon SHA-256'
