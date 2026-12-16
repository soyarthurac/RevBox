# Makes RevBox's Android signing key on this computer and stores it as the four GitHub secrets the release workflow
# signs the APK with (REVBOX_KEYSTORE_BASE64, REVBOX_STORE_PASSWORD, REVBOX_KEY_ALIAS, REVBOX_KEY_PASSWORD).
#
# Run it once, in PowerShell, with the GitHub CLI signed in (gh auth login):
#   irm https://raw.githubusercontent.com/soyarthurac/RevBox/main/tools/setup-signing.ps1 | iex
#
# The key and its password stay in Documents\RevBox-firma on this computer and in the repository's secrets; they are
# never printed. Keep a copy of that folder somewhere safe: every RevBox update for Android must be signed with this
# same key, or the phone refuses it. Run again with -Force only to replace the key (the phone app then has to be
# uninstalled once).
param(
    [string]$Repo = 'soyarthurac/RevBox',
    [switch]$Force
)
$ErrorActionPreference = 'Stop'

function Find-Keytool {
    $cmd = Get-Command keytool -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @()
    if ($env:JAVA_HOME) { $candidates += Join-Path $env:JAVA_HOME 'bin\keytool.exe' }
    $candidates += "$env:ProgramFiles\Android\Android Studio\jbr\bin\keytool.exe"
    $candidates += Get-ChildItem "$env:ProgramFiles\Microsoft\jdk-*\bin\keytool.exe" -ErrorAction SilentlyContinue | ForEach-Object FullName
    $candidates += Get-ChildItem "$env:ProgramFiles\Eclipse Adoptium\*\bin\keytool.exe" -ErrorAction SilentlyContinue | ForEach-Object FullName
    $candidates += Get-ChildItem "$env:ProgramFiles\Java\*\bin\keytool.exe" -ErrorAction SilentlyContinue | ForEach-Object FullName
    foreach ($c in $candidates) { if ($c -and (Test-Path $c)) { return $c } }
    return $null
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw 'Install the GitHub CLI first: winget install GitHub.cli, then gh auth login' }
gh auth status *> $null
if ($LASTEXITCODE) { throw 'Sign in to the GitHub CLI first: gh auth login --web' }

$dir = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'RevBox-firma'
$keystore = Join-Path $dir 'revbox-release.p12'
$passwordFile = Join-Path $dir 'password.txt'
$alias = 'revbox'

if ((Test-Path $keystore) -and -not $Force) {
    Write-Host "There is already a key in $dir; it is uploaded again (run with -Force to make a new one)."
    $password = (Get-Content $passwordFile -Raw).Trim()
} else {
    $keytool = Find-Keytool
    if (-not $keytool) {
        Write-Host 'keytool (Java) not found: installing Microsoft OpenJDK 17 with winget...'
        winget install -e --id Microsoft.OpenJDK.17 --accept-package-agreements --accept-source-agreements | Out-Host
        $keytool = Find-Keytool
        if (-not $keytool) { throw 'keytool is still missing; open a new PowerShell window and run this again' }
    }
    New-Item -ItemType Directory -Force $dir | Out-Null
    if (Test-Path $keystore) { Remove-Item $keystore -Force }
    $chars = [char[]]'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789'
    $bytes = [byte[]]::new(32)
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $password = -join ($bytes | ForEach-Object { $chars[$_ % $chars.Length] })
    & $keytool -genkeypair -keystore $keystore -storetype PKCS12 -alias $alias -keyalg RSA -keysize 4096 -validity 36500 `
        -storepass $password -keypass $password -dname 'CN=RevBox, O=RevBox' | Out-Null
    if ($LASTEXITCODE -or -not (Test-Path $keystore)) { throw 'keytool could not make the key' }
    Set-Content -Path $passwordFile -Value $password -NoNewline -Encoding ascii
    Write-Host "Key made in $dir"
}

$base64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($keystore))
$secrets = [ordered]@{
    REVBOX_KEYSTORE_BASE64 = $base64
    REVBOX_STORE_PASSWORD  = $password
    REVBOX_KEY_ALIAS       = $alias
    REVBOX_KEY_PASSWORD    = $password
}
foreach ($name in $secrets.Keys) {
    gh secret set $name -R $Repo --body $secrets[$name] | Out-Null
    if ($LASTEXITCODE) { throw "could not store the secret $name in $Repo" }
}
Write-Host ''
Write-Host "Done: the release workflow of $Repo signs the APK with this key."
Write-Host "Keep a copy of $dir somewhere safe (a USB stick, your cloud drive)."
