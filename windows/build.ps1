param(
    [ValidateSet("build", "test", "run", "clean")]
    [string]$Action = "build"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$BuildDir = Join-Path $Root "build"
$Fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$Csc = Join-Path $Fx "csc.exe"
$Wpf = Join-Path $Fx "WPF"

if (-not (Test-Path $Csc)) {
    throw "C# compiler not found at $Csc"
}

if ($Action -eq "clean") {
    if (Test-Path $BuildDir) { Remove-Item -Recurse -Force $BuildDir }
    Write-Host "Cleaned $BuildDir"
    exit 0
}

New-Item -ItemType Directory -Force -Path $BuildDir | Out-Null

$CoreFiles = @(Get-ChildItem (Join-Path $Root "src\Core") -Filter "*.cs" | ForEach-Object { $_.FullName })
$AppFiles  = @(Get-ChildItem (Join-Path $Root "src\App")  -Filter "*.cs" | ForEach-Object { $_.FullName })
$TestFiles = @(Get-ChildItem (Join-Path $Root "src\Tests") -Filter "*.cs" | ForEach-Object { $_.FullName })

$CoreRefs = @(
    "/r:$Fx\System.dll",
    "/r:$Fx\System.Core.dll",
    "/r:$Fx\System.Web.Extensions.dll",
    "/r:$Wpf\UIAutomationClient.dll",
    "/r:$Wpf\UIAutomationTypes.dll",
    "/r:$Wpf\WindowsBase.dll"
)

$AppRefs = $CoreRefs + @(
    "/r:$Fx\System.Drawing.dll",
    "/r:$Fx\System.Windows.Forms.dll",
    "/r:$Fx\System.Xaml.dll",
    "/r:$Wpf\PresentationCore.dll",
    "/r:$Wpf\PresentationFramework.dll"
)

$AppExe = Join-Path $BuildDir "Birdcage.exe"
$TestExe = Join-Path $BuildDir "BirdcageTests.exe"
$Manifest = Join-Path $Root "src\App\app.manifest"

Write-Host "Compiling Birdcage.exe..."
& $Csc /nologo /target:winexe /platform:x64 /optimize+ "/win32manifest:$Manifest" "/out:$AppExe" @AppRefs @CoreFiles @AppFiles
if ($LASTEXITCODE -ne 0) { throw "Birdcage.exe compilation failed" }
Write-Host "Built $AppExe"

if ($Action -eq "test") {
    Write-Host "Compiling BirdcageTests.exe..."
    & $Csc /nologo /target:exe /platform:x64 "/out:$TestExe" @CoreRefs @CoreFiles @TestFiles
    if ($LASTEXITCODE -ne 0) { throw "BirdcageTests.exe compilation failed" }
    Write-Host "Running BirdcageTests.exe..."
    & $TestExe
    if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
}
elseif ($Action -eq "run") {
    Start-Process -FilePath $AppExe
}
