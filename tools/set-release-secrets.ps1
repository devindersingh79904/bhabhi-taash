# Puts release secrets into this repository on GitHub. Nothing is shown or saved on disk.
# Run it yourself in a terminal in the project folder. Every part is optional, so it can be run again later:
#   .\tools\set-release-secrets.ps1                                   asks for the passwords only
#   .\tools\set-release-secrets.ps1 -License C:\ProgramData\Unity\Unity_lic.ulf
#   .\tools\set-release-secrets.ps1 -PlayKey C:\path\service-account.json
#   .\tools\set-release-secrets.ps1 -Keystore C:\path\upload.jks -Alias upload
# Press Enter at a question to leave that secret as it is. Details: docs/release.md
param([string]$Keystore, [string]$Alias, [string]$License, [string]$PlayKey)
$ErrorActionPreference = 'Stop'
$OutputEncoding = [Text.UTF8Encoding]::new($false)
foreach ($file in $Keystore, $License, $PlayKey) {
    if ($file -and -not (Test-Path $file -PathType Leaf)) { throw "File not found: $file" }
}

function Set-Secret([string]$Name, [string]$Value) {
    if (-not $Value) { "$Name left as it is"; return }
    $Value | gh secret set $Name
    if ($LASTEXITCODE) { throw "GitHub refused $Name" }
}

function Read-Hidden([string]$Question) {
    [Net.NetworkCredential]::new('', (Read-Host $Question -AsSecureString)).Password
}

if ($Keystore) { Set-Secret ANDROID_KEYSTORE_BASE64 ([Convert]::ToBase64String([IO.File]::ReadAllBytes((Resolve-Path $Keystore)))) }
if ($Alias) { Set-Secret ANDROID_KEYALIAS_NAME $Alias }
if ($License) { Set-Secret UNITY_LICENSE (Get-Content $License -Raw) }
if ($PlayKey) { Set-Secret PLAY_SERVICE_ACCOUNT_JSON (Get-Content $PlayKey -Raw) }

$store = Read-Hidden 'Keystore password'
Set-Secret ANDROID_KEYSTORE_PASS $store
$key = Read-Hidden 'Key password (Enter = same as the keystore password)'
Set-Secret ANDROID_KEYALIAS_PASS $(if ($key) { $key } else { $store })
Set-Secret UNITY_EMAIL (Read-Host 'Unity account email')
Set-Secret UNITY_PASSWORD (Read-Hidden 'Unity account password')

$needed = 'UNITY_LICENSE', 'UNITY_EMAIL', 'UNITY_PASSWORD', 'ANDROID_KEYSTORE_BASE64', 'ANDROID_KEYSTORE_PASS', 'ANDROID_KEYALIAS_NAME', 'ANDROID_KEYALIAS_PASS', 'PLAY_SERVICE_ACCOUNT_JSON'
$have = gh secret list --json name --jq '.[].name'
foreach ($name in $needed) { '{0,-28} {1}' -f $name, $(if ($have -contains $name) { 'set' } else { 'MISSING' }) }
