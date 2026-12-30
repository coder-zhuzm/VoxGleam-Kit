param([switch]$Test,[string]$Version)
$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) {throw 'Install .NET Framework 4.8 on 64-bit Windows.'}
if ([string]::IsNullOrWhiteSpace($Version)) {
  if (!(Test-Path -LiteralPath .\VERSION)) {throw 'Missing VERSION file.'}
  $Version = (Get-Content -LiteralPath .\VERSION -Raw).Trim()
}
if ($Version -notmatch '^(\d{1,5})\.(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?$') {
  throw "Invalid version '$Version'. Expected YY.MMDD.NN (e.g. 26.1230.01)."
}
$parts = @([int]$Matches[1],[int]$Matches[2],[int]$Matches[3],$(if($Matches[4]){[int]$Matches[4]}else{0}))
foreach($p in $parts){if($p -gt 65535){throw "Version segment '$p' exceeds 65535."}}
$peVersion = $parts -join '.'
Add-Type -AssemblyName System.Drawing
$icon = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PWD "kit.ico")))
$icon.Write([int16]0)
$icon.Write([int16]1)
$icon.Write([int16]1)
$icon.Write([byte]128)
$icon.Write([byte]128)
$icon.Write([int16]0)
$icon.Write([int16]1)
$icon.Write([int16]32)
$canvas = [Drawing.Bitmap]::new(128,128)
$g = [Drawing.Graphics]::FromImage($canvas)
$g.SmoothingMode = 'AntiAlias'
$bg = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#103932"))
$stroke = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml("#8DE3BE"),10)
$stroke.StartCap='Round'
$stroke.EndCap='Round'
$g.FillRectangle($bg,24,4,80,120)
$g.FillRectangle($bg,4,24,120,80)
foreach($x in 4,84){foreach($y in 4,84){$g.FillEllipse($bg,$x,$y,40,40)}}
foreach($i in 0..4){$x=26+19*$i;$h=@(8,24,37,17,8)[$i];$g.DrawLine($stroke,$x,(64-$h),$x,(64+$h))}
$stream=[IO.MemoryStream]::new()
$canvas.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
$icon.Write([int]$stream.Length)
$icon.Write([int]22)
$icon.Write($stream.ToArray())
$icon.Dispose()
$stream.Dispose()
$g.Dispose()
$canvas.Dispose()
$bg.Dispose()
$stroke.Dispose()
$tmpDir = Join-Path ([IO.Path]::GetTempPath()) ("voxgleam-build-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null
try {
  $utf8NoBom = [Text.UTF8Encoding]::new($false)
  $verCs = Join-Path $tmpDir 'VersionInfo.g.cs'
  $verCode = "using System.Reflection;`r`n[assembly:AssemblyVersion(`"$peVersion`")]`r`n[assembly:AssemblyFileVersion(`"$peVersion`")]`r`n[assembly:AssemblyInformationalVersion(`"$Version`")]`r`n"
  [IO.File]::WriteAllText($verCs, $verCode, $utf8NoBom)
  $manifestTmp = Join-Path $tmpDir 'app.manifest'
  $manifestText = [IO.File]::ReadAllText((Join-Path $PWD 'app.manifest'), $utf8NoBom)
  $manifestText = [regex]::Replace($manifestText, '(<assemblyIdentity\s+[^>]*version=")[^"]+(")', ('${1}' + $peVersion + '${2}'))
  [IO.File]::WriteAllText($manifestTmp, $manifestText, $utf8NoBom)
  $refs=@('/nologo','/optimize+','/platform:x64','/utf8output',"/win32manifest:$manifestTmp",'/resource:Main.xaml,Main.xaml','/resource:Themes.xaml,Themes.xaml','/r:System.Xaml.dll','/r:System.ServiceProcess.dll','/r:System.Net.Http.dll','/r:Microsoft.CSharp.dll','/r:System.Windows.Forms.dll',"/r:$framework\WPF\WindowsBase.dll","/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\PresentationFramework.dll")
  & $csc @refs /target:winexe /win32icon:kit.ico /out:VoxGleamKit.exe App.cs Theme.cs Motion.cs PagesAudio.cs PagesSystem.cs Core.cs Network.cs HostText.cs SystemTools.cs Catalog.cs Audio.cs Cleanup.cs $verCs
  if($LASTEXITCODE){throw 'Build failed'}
  if($Test){
    & $csc @refs /target:exe /main:Yuyin.Tests /out:Tests.exe App.cs Theme.cs Motion.cs PagesAudio.cs PagesSystem.cs Core.cs Network.cs HostText.cs SystemTools.cs Catalog.cs Audio.cs Cleanup.cs Tests.cs $verCs
    if($LASTEXITCODE){throw 'Test build failed'}
    & .\Tests.exe
    if($LASTEXITCODE){throw 'Tests failed'}
  }
} finally {
  Remove-Item -LiteralPath $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Output (Get-Item -LiteralPath .\VoxGleamKit.exe).Length