# Puts the release secrets into this repository on GitHub. Nothing is shown or saved on disk.
# Run it yourself in a terminal in the project folder:
#   .\tools\set-release-secrets.ps1 -Keystore C:\path\upload.jks -License C:\ProgramData\Unity\Unity_lic.ulf
# Add -PlayKey C:\path\service-account.json once you have the Google Play key. Details: docs/release.md
param(
    [Parameter(Mandatory)][string]$Keystore,
    [Parameter(Mandatory)][string]$License,
    [string]$PlayKey
)
$ErrorActionPreference = 'Stop'
$OutputEncoding = [Text.UTF8Encoding]::new($false)
foreach ($file in $Keystore, $License, $PlayKey) {
    if ($file -and -not (Test-Path $file -PathType Leaf)) { throw "File not found: $file" }
}

function Set-Secret([string]$Name, [string]$Value) {
    if (-not $Value) { throw "$Name is empty" }
    $Value | gh secret set $Name
    if ($LASTEXITCODE) { throw "GitHub refused $Name" }
}

function Read-Hidden([string]$Question) {
    [Net.NetworkCredential]::new('', (Read-Host $Question -AsSecureString)).Password
}

Set-Secret UNITY_LICENSE (Get-Content $License -Raw)
Set-Secret UNITY_EMAIL (Read-Host 'Unity account email')
Set-Secret UNITY_PASSWORD (Read-Hidden 'Unity account password')
Set-Secret ANDROID_KEYSTORE_BASE64 ([Convert]::ToBase64String([IO.File]::ReadAllBytes((Resolve-Path $Keystore))))
Set-Secret ANDROID_KEYSTORE_PASS (Read-Hidden 'Keystore password')
Set-Secret ANDROID_KEYALIAS_NAME (Read-Host 'Key alias')
Set-Secret ANDROID_KEYALIAS_PASS (Read-Hidden 'Key password')
if ($PlayKey) { Set-Secret PLAY_SERVICE_ACCOUNT_JSON (Get-Content $PlayKey -Raw) }
else { 'PLAY_SERVICE_ACCOUNT_JSON not set: builds will work, uploads to Google Play will not.' }
gh secret list
