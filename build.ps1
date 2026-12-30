# Gera build\EWR-Setup.exe. Requer o SDK do .NET 8 e o Inno Setup.
param(
    [string]$EwrVersion = '1.6.2',
    # SHA-256 do EWR-v<versão>-win.zip, como publicado na página de Releases do EWR.
    [string]$EwrSha256 = '57f6389c56b97053bde56b02b9a56dfba60502bb5f2627876c3826436beff7e9',
    [string]$Iscc = 'ISCC.exe',
    # Número da versão experimental: -Dev 2 gera a <Version>-dev.2. Sem ele, gera a versão estável.
    [ValidateRange(1, 999999)][int]$Dev
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Set-Location $PSScriptRoot
if (Test-Path build) { Remove-Item build -Recurse -Force }
New-Item -ItemType Directory build\engine | Out-Null

Invoke-WebRequest -UseBasicParsing "https://github.com/RxNaison/Epson-Waste-Reset/releases/download/v$EwrVersion/EWR-v$EwrVersion-win.zip" -OutFile build\ewr.zip
if ((Get-FileHash build\ewr.zip -Algorithm SHA256).Hash -ne $EwrSha256) { throw 'O zip do EWR nao confere com o SHA-256 esperado.' }
Expand-Archive build\ewr.zip build\zip
Copy-Item build\zip\EWR\ewr.exe, build\zip\EWR\database.json build\engine

$experimental = @(if ($Dev) { "-p:EwrGuiDev=$Dev" })
dotnet publish src -c Release -r win-x64 --self-contained true -p:DebugType=none @experimental -o build\app
if ($LASTEXITCODE) { throw 'dotnet publish falhou.' }
& $Iscc /Q "/DEngineDir=$PSScriptRoot\build\engine" "/DEngineVersion=$EwrVersion" installer.iss
if ($LASTEXITCODE) { throw 'O Inno Setup falhou.' }
Get-FileHash build\EWR-Setup.exe -Algorithm SHA256 | Format-List Path, Hash
