param(
    [string]$OutExe = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$bin = Join-Path $root "bin"
$src = Join-Path $root "src"
$uiSrc = Join-Path $root "ui"
$uiDst = Join-Path $bin "ui"

if ([string]::IsNullOrWhiteSpace($OutExe)) {
    $OutExe = Join-Path $bin "AuraWall.exe"
}

$wv2Managed = "C:\gemini wok\WebView2Lib\pkg\lib\net462"
$wv2Native = "C:\gemini wok\WebView2Lib\pkg\runtimes\win-x64\native"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (!(Test-Path $bin)) { New-Item -ItemType Directory -Path $bin | Out-Null }
if (!(Test-Path $uiDst)) { New-Item -ItemType Directory -Path $uiDst | Out-Null }

Copy-Item "$wv2Managed\Microsoft.Web.WebView2.Core.dll" $bin -Force
Copy-Item "$wv2Managed\Microsoft.Web.WebView2.WinForms.dll" $bin -Force
Copy-Item "$wv2Native\WebView2Loader.dll" $bin -Force
Copy-Item "$uiSrc\*" $uiDst -Recurse -Force

$csFiles = Get-ChildItem "$src\*.cs" | ForEach-Object { $_.FullName }

& $csc `
    /target:winexe `
    /platform:x64 `
    /optimize+ `
    /unsafe `
    /win32icon:"$root\aurawall.ico" `
    /out:"$OutExe" `
    /reference:"System.dll" `
    /reference:"System.Core.dll" `
    /reference:"System.Drawing.dll" `
    /reference:"System.Windows.Forms.dll" `
    /reference:"System.Web.Extensions.dll" `
    /reference:"$bin\Microsoft.Web.WebView2.Core.dll" `
    /reference:"$bin\Microsoft.Web.WebView2.WinForms.dll" `
    /resource:"$bin\Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.Core.dll" `
    /resource:"$bin\Microsoft.Web.WebView2.WinForms.dll,Microsoft.Web.WebView2.WinForms.dll" `
    /resource:"$bin\WebView2Loader.dll,WebView2Loader.dll" `
    /resource:"$uiSrc\index.html,ui.index.html" `
    /resource:"$uiSrc\styles.css,ui.styles.css" `
    /resource:"$uiSrc\app.js,ui.app.js" `
    $csFiles

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $OutExe"
