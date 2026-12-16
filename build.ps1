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

$wv2Pkg = $null
$candidates = @(
    (Join-Path $root "WebView2Lib\pkg"),
    "C:\gemini wok\WebView2Lib\pkg"
)
foreach ($c in $candidates) {
    if (Test-Path (Join-Path $c "lib\net462\Microsoft.Web.WebView2.Core.dll")) {
        $wv2Pkg = $c
        break
    }
}
if (!$wv2Pkg) {
    $wv2Pkg = Join-Path $root "WebView2Lib\pkg"
    $nupkgZip = Join-Path $root "WebView2Lib\webview2.zip"
    New-Item -ItemType Directory -Path $wv2Pkg -Force | Out-Null
    Write-Host "Downloading Microsoft.Web.WebView2 1.0.2903.40 from NuGet..."
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -Uri "https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/1.0.2903.40" -OutFile $nupkgZip -UseBasicParsing
    Expand-Archive -Path $nupkgZip -DestinationPath $wv2Pkg -Force
    Remove-Item $nupkgZip -Force -ErrorAction SilentlyContinue
}

$wv2Managed = Join-Path $wv2Pkg "lib\net462"
$wv2Native = Join-Path $wv2Pkg "runtimes\win-x64\native"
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
    /reference:"System.IO.Compression.dll" `
    /reference:"System.IO.Compression.FileSystem.dll" `
    /reference:"$bin\Microsoft.Web.WebView2.Core.dll" `
    /reference:"$bin\Microsoft.Web.WebView2.WinForms.dll" `
    /resource:"$bin\Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.Core.dll" `
    /resource:"$bin\Microsoft.Web.WebView2.WinForms.dll,Microsoft.Web.WebView2.WinForms.dll" `
    /resource:"$bin\WebView2Loader.dll,WebView2Loader.dll" `
    /resource:"$uiSrc\index.html,ui.index.html" `
    /resource:"$uiSrc\styles.css,ui.styles.css" `
    /resource:"$uiSrc\i18n_extra.js,ui.i18n_extra.js" `
    /resource:"$uiSrc\app.js,ui.app.js" `
    $csFiles

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $OutExe"
