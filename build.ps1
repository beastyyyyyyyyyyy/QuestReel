param([switch]$Test)
$ErrorActionPreference='Stop'
$net=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $net 'WPF'
$csc=Join-Path $net 'csc.exe'
$base=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\UnionMetadata'
$metadata=Get-ChildItem -Path "$base\10.*\Windows.winmd" -File |
    Sort-Object { [version]$_.Directory.Name } -Descending | Select-Object -First 1
$runtime=Get-ChildItem -Path "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4*\System.Runtime.dll" -File |
    Select-Object -First 1
if(!$metadata -or !$runtime -or !(Test-Path $csc)){throw 'Install .NET Framework 4.8 and a Windows SDK with Windows.winmd.'}
$refs=@('/nologo','/r:System.Drawing.dll',"/r:$net\System.Runtime.WindowsRuntime.dll","/r:$($runtime.FullName)","/r:$($metadata.FullName)",
    '/r:System.Windows.Forms.dll','/r:System.Xaml.dll',"/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll","/r:$wpf\WindowsBase.dll",
    '/platform:x64','/optimize+','/codepage:65001')
$files=@('Reader.cs','Shelf.cs','Desktop.cs','Queue.cs','Accounts.cs')
Push-Location -LiteralPath $PSScriptRoot
try {
    if($Test){
        & $csc @refs /out:AccountTests.exe @files AccountTests.cs
        if($LASTEXITCODE -ne 0){throw 'Test build failed.'}
        & .\AccountTests.exe
        if($LASTEXITCODE -ne 0){throw 'Tests failed.'}
    }else{
        & $csc @refs /target:winexe /out:QuestReel.exe /win32icon:app.ico /resource:Main.xaml,Main.xaml @files App.cs
        if($LASTEXITCODE -ne 0){throw 'Build failed.'}
    }
} finally { Pop-Location }
