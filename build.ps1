param(
    [string]$Configuration = 'Release',
    [switch]$Run
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

# SDK 装在 C:\CodePath\dotnet，不依赖系统 PATH 里的 dotnet。
$dotnet = 'C:\CodePath\dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) {
    $dotnet = 'dotnet'
}

Write-Host '=== 发布（自包含单文件, win-x64） ===' -ForegroundColor Cyan

# WinForms 不支持 Native AOT（SDK 报 NETSDK1175），因此走自包含单文件：
# 目标机无需安装 .NET 运行时，产物约 47 MB。
& $dotnet publish 'src\Win11EasyConfig.App\Win11EasyConfig.App.csproj' -c $Configuration

$exe = Join-Path $root "src\Win11EasyConfig.App\bin\$Configuration\net10.0-windows\win-x64\publish\Win11EasyConfig.exe"

if (-not (Test-Path $exe)) {
    throw "未找到发布产物：$exe"
}

$size = [math]::Round((Get-Item $exe).Length / 1MB, 2)
Write-Host "输出：$exe（$size MB）" -ForegroundColor Green

if ($Run) {
    Start-Process -FilePath $exe
}
