param([switch]$Test)
$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) {throw 'Install .NET Framework 4.8 on 64-bit Windows.'}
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
$refs=@('/nologo','/optimize+','/platform:x64','/utf8output','/win32manifest:app.manifest','/resource:Main.xaml,Main.xaml','/r:System.Xaml.dll','/r:System.ServiceProcess.dll','/r:System.Net.Http.dll','/r:Microsoft.CSharp.dll','/r:System.Windows.Forms.dll',"/r:$framework\WPF\WindowsBase.dll","/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\PresentationFramework.dll")
& $csc @refs /target:winexe /win32icon:kit.ico /out:VoxGleamKit.exe App.cs Core.cs Network.cs HostText.cs SystemTools.cs Catalog.cs Audio.cs Cleanup.cs
if($LASTEXITCODE){throw 'Build failed'}
if($Test){
  & $csc @refs /target:exe /main:Yuyin.Tests /out:Tests.exe App.cs Core.cs Network.cs HostText.cs SystemTools.cs Catalog.cs Audio.cs Cleanup.cs Tests.cs
  if($LASTEXITCODE){throw 'Test build failed'}
  & .\Tests.exe
  if($LASTEXITCODE){throw 'Tests failed'}
}
Write-Output (Get-Item -LiteralPath .\VoxGleamKit.exe).Length