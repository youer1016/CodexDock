param([string]$Output = (Join-Path $PSScriptRoot 'CodexDock.exe'))

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$compiler = Join-Path $framework 'csc.exe'
$sources = 'Accounts.cs', 'Strings.cs', 'CodexClient.cs', 'Telemetry.cs', 'MainWindow.cs', 'Tray.cs' | ForEach-Object { Join-Path $PSScriptRoot $_ }
$icon = Join-Path $PSScriptRoot 'AppIcon.ico'
& $compiler /nologo /codepage:65001 /target:winexe /optimize+ /utf8output `
    "/out:$Output" `
    /reference:System.Windows.Forms.dll `
    /reference:System.Drawing.dll `
    /reference:System.Security.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Net.Http.dll `
    /reference:System.Xaml.dll `
    "/reference:$(Join-Path $wpf 'PresentationFramework.dll')" `
    "/reference:$(Join-Path $wpf 'PresentationCore.dll')" `
    "/reference:$(Join-Path $wpf 'WindowsBase.dll')" `
    "/win32icon:$icon" "/resource:$icon,AppIcon.ico" $sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
