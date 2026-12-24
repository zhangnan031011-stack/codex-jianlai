param([string]$Destination = (Join-Path $PSScriptRoot 'JianLai.exe'))
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'This project requires the 64-bit .NET Framework 4.8 Windows compiler.' }
$names = @('Program','Launch','Studio','Controls','Theme','CodexSettings','Art','Inscription','Sword','Scene','Air','InkLayer','LayerHost','ChatMotion','ScrollScene','ScrollActors','ScrollStage')
$files = $names | ForEach-Object { Join-Path $PSScriptRoot "src\$_.cs" }
$refs = @('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object { "/reference:$fx\WPF\$_.dll" }
$images = @('moon','snow','scroll','gold','charcoal')
if (!(Test-Path -LiteralPath "$PSScriptRoot\art\gold.png") -or !(Test-Path -LiteralPath "$PSScriptRoot\art\charcoal.png")) {
    $images = @('moon','snow','scroll','title')
}
$res = $images | ForEach-Object { "/resource:$PSScriptRoot\art\$_.png,$_.png" }
& $csc /nologo /codepage:65001 /optimize+ /platform:anycpu /utf8output /target:winexe /main:JianLai.Program "/out:$Destination" /reference:System.Core.dll /reference:System.Xaml.dll /reference:System.Web.Extensions.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:Microsoft.CSharp.dll $refs $res "/resource:$PSScriptRoot\art\studio.ico,studio.ico" "/win32icon:$PSScriptRoot\art\jianlai.ico" "/win32manifest:$PSScriptRoot\src\app.manifest" $files
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
Write-Output "Built $Destination"
