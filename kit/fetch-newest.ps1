# Brings this folder up to the newest finished version, for "Publish newest.cmd". It publishes nothing itself.
#
# - The branch "published-build" of the public repository holds the list of all files of the newest version
#   (files.txt: "build: <name>", then "<sha256> <path>"), and only the files that this folder may lack.
# - Every file is compared with that list before anything in this folder changes. A file that is missing or different
#   stops the script, and the folder stays as it was.
# - The version of before is kept in "site-previous", for "Go back.cmd".
# - Collected price history (App_Data/collected-history) is not in the public list. What this folder has of it stays.
param(
    [string]$NewestAddress = 'https://api.github.com/repos/ThorDorf/virtualeconomyindex/commits/published-build',
    [string]$DownloadAddress = 'https://codeload.github.com/ThorDorf/virtualeconomyindex/zip/',
    [switch]$GoBack
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
Set-Location -LiteralPath $PSScriptRoot
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = $PSScriptRoot

# Whatever goes wrong ends with one sentence, not with code.
trap {
    Write-Host ''
    Write-Host $_.Exception.Message -ForegroundColor Yellow
    Write-Host 'Nothing was published; the live site is as it was. Double-click it again. If it stops twice, send Claude a picture of this window.'
    exit 1
}

# Windows refuses to rename or delete a folder while any program has a file in it open, for example the virus scanner
# that looks at new files, or File Explorer. That passes, so the step is tried again. Returns whether it worked.
function Invoke-Patiently([scriptblock]$step, [string]$name, [int]$seconds) {
    $until = (Get-Date).AddSeconds($seconds)
    $told = $false
    while ($true) {
        try { $null = & $step; return $true }
        catch {
            if ((Get-Date) -ge $until) { return $false }
            if (-not $told) { Write-Host "Waiting for Windows to let go of the folder $name, usually because the virus scanner reads it. This can take a minute."; $told = $true }
            Start-Sleep -Seconds 2
        }
    }
}

function Remove-Folder([string]$name, [switch]$MayStay) {
    $path = Join-Path $root $name
    if (-not (Test-Path -LiteralPath $path)) { return }
    $isGone = Invoke-Patiently { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force } } $name $(if ($MayStay) { 6 } else { 60 })
    if (-not $isGone -and -not $MayStay) { throw "Another program has a file open in the folder $name. Close File Explorer and other programs that show this folder, or restart the computer." }
}

# Renames a folder. When Windows keeps refusing, the files are copied instead, which works while others read them.
function Move-Folder([string]$from, [string]$to, [switch]$KeepWhenCopied) {
    $source = Join-Path $root $from
    $target = Join-Path $root $to
    if (-not (Test-Path -LiteralPath $target) -and (Invoke-Patiently { [IO.Directory]::Move($source, $target) } $from 20)) { return }
    Write-Host "Copying the files of $from instead."
    $wanted = @{}
    foreach ($file in [IO.Directory]::GetFiles($source, '*', [IO.SearchOption]::AllDirectories)) {
        $relative = $file.Substring($source.Length + 1)
        $wanted[$relative] = $true
        $copy = Join-Path $target $relative
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($copy))
        if (-not (Invoke-Patiently { [IO.File]::Copy($file, $copy, $true) } $to 60)) { throw "Another program has $relative open in the folder $to. Close File Explorer and other programs that show this folder, or restart the computer." }
    }
    foreach ($file in [IO.Directory]::GetFiles($target, '*', [IO.SearchOption]::AllDirectories)) {
        if ($wanted.ContainsKey($file.Substring($target.Length + 1))) { continue }
        if (-not (Invoke-Patiently { [IO.File]::Delete($file) } $to 60)) { throw "An old file in the folder $to could not be deleted, because another program has it open. Restart the computer." }
    }
    if (-not $KeepWhenCopied) { Remove-Folder $from -MayStay }
}

# Makes a prepared folder the site of this folder, and the site of before the previous one.
# While the new files go in, build.txt says "unfinished <build of before>": then "site-replaced" is whole and "site" may not
# be. "Publish site" refuses that, and the next run puts the site of before back first.
function Switch-Site([string]$prepared, [string]$build) {
    $buildFile = Join-Path $root 'build.txt'
    $previousBuild = "$(Get-Content -LiteralPath $buildFile -TotalCount 1)".Trim()
    Remove-Folder 'site-replaced'
    Move-Folder 'site' 'site-replaced' -KeepWhenCopied
    Set-Content -LiteralPath $buildFile -Value "unfinished $previousBuild" -Encoding ASCII
    Move-Folder $prepared 'site'
    Set-Content -LiteralPath $buildFile -Value $build -Encoding ASCII
    # The new version is in place. What follows only keeps the version of before, so it does not stop the publishing.
    try {
        Remove-Folder 'site-previous'
        Move-Folder 'site-replaced' 'site-previous'
        Set-Content -LiteralPath (Join-Path $root 'build-previous.txt') -Value $previousBuild -Encoding ASCII
    }
    catch { Write-Host '"Go back" does not have the version of before this time. Everything else continues.' -ForegroundColor Yellow }
}

# A run that was cut off left the site under another name, or half of the new one.
$unfinished = [regex]::Match("$(Get-Content -LiteralPath 'build.txt' -TotalCount 1)", '^unfinished (.*)$')
if ((Test-Path -LiteralPath 'site-replaced') -and ($unfinished.Success -or -not (Test-Path -LiteralPath 'site'))) {
    Move-Folder 'site-replaced' 'site' -KeepWhenCopied
    if ($unfinished.Success) { Set-Content -LiteralPath (Join-Path $root 'build.txt') -Value $unfinished.Groups[1].Value.Trim() -Encoding ASCII }
}

if ($GoBack) {
    if (-not (Test-Path -LiteralPath 'site-previous')) { throw 'This folder holds no earlier version. Nothing was changed.' }
    $build = "$(Get-Content -LiteralPath 'build-previous.txt' -TotalCount 1)".Trim()
    Switch-Site 'site-previous' $build
    Write-Host "This folder is back at $build."
    exit 0
}

Write-Host 'Looking for the newest version.'
# The address with the commit in it is never an old copy, which the address of a branch can be for some minutes.
$commit = (Invoke-RestMethod -UseBasicParsing -Uri $NewestAddress -Headers @{ 'User-Agent' = 'publish-newest'; 'Cache-Control' = 'no-cache' }).sha
if ("$commit" -notmatch '^[0-9a-f]{40}$') { throw 'GitHub did not say which version is the newest. Nothing was changed. Try again in a few minutes.' }

Remove-Folder 'download'
$null = New-Item -ItemType Directory -Path (Join-Path $root 'download')
$zip = Join-Path $root 'download/newest.zip'
Invoke-WebRequest -UseBasicParsing -Uri "$DownloadAddress$commit" -OutFile $zip -Headers @{ 'User-Agent' = 'publish-newest' }
$incoming = Join-Path $root 'site-incoming'
Remove-Folder 'site-incoming'
$null = New-Item -ItemType Directory -Path $incoming

# Read straight from the zip: a path on Windows may not be longer than 260 characters, so it is not extracted first.
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = @{}
    foreach ($entry in $archive.Entries) {
        $inside = $entry.FullName.Substring($entry.FullName.IndexOf('/') + 1)
        if ($inside -and -not $inside.EndsWith('/')) { $entries[$inside] = $entry }
    }
    if (-not $entries.ContainsKey('files.txt')) { throw 'The download holds no list of files. Nothing was changed.' }
    $reader = New-Object IO.StreamReader($entries['files.txt'].Open())
    try { $lines = $reader.ReadToEnd().Split("`n") } finally { $reader.Dispose() }
    $build = ''
    $sha256 = [Security.Cryptography.SHA256]::Create()
    $count = 0
    foreach ($line in $lines) {
        if ($line -match '^build: ([\w.-]+)$') { $build = $Matches[1]; continue }
        if ($line -notmatch '^([0-9a-f]{64}) (.+)$') { continue }
        $hash = $Matches[1]
        $path = $Matches[2]
        if ($path -match '(^|/)\.\.(/|$)' -or $path -match '[:\\]' -or $path.StartsWith('/')) { throw "The list names a wrong path: $path. Nothing was changed." }
        $target = Join-Path $incoming $path
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        if ($entries.ContainsKey("site/$path")) { [IO.Compression.ZipFileExtensions]::ExtractToFile($entries["site/$path"], $target, $true) }
        elseif ([IO.File]::Exists((Join-Path $root "site/$path"))) { [IO.File]::Copy((Join-Path $root "site/$path"), $target, $true) }
        else { throw "This folder lacks $path, and the download does not have it. Nothing was changed. Ask Claude for a whole zip." }
        $stream = [IO.File]::OpenRead($target)
        try { $actual = [BitConverter]::ToString($sha256.ComputeHash($stream)).Replace('-', '').ToLowerInvariant() } finally { $stream.Dispose() }
        if ($actual -cne $hash) { throw "$path is not the file of the newest version. Nothing was changed. Ask Claude for a whole zip." }
        $count++
    }
    if (-not $build -or $count -lt 600) { throw 'The list of files is not whole. Nothing was changed.' }

    # The other files of this folder are renewed too. Not the two .cmd files that can be running, because Windows reads those while they run.
    foreach ($inside in @($entries.Keys | Where-Object { $_ -match '^kit/[^/\\:]+\.(ps1|cmd|txt|htm)$' -and $_ -notin @('kit/Publish newest.cmd', 'kit/Go back.cmd') })) {
        $null = Invoke-Patiently { [IO.Compression.ZipFileExtensions]::ExtractToFile($entries[$inside], (Join-Path $root $inside.Substring(4)), $true) } $inside.Substring(4) 10
    }
}
finally { $archive.Dispose() }

$history = Join-Path $root 'site/App_Data/collected-history'
if (Test-Path -LiteralPath $history) {
    $null = [IO.Directory]::CreateDirectory((Join-Path $incoming 'App_Data'))
    Copy-Item -LiteralPath $history -Destination (Join-Path $incoming 'App_Data/collected-history') -Recurse
}

$current = "$(Get-Content -LiteralPath 'build.txt' -TotalCount 1)".Trim()
if ($build -eq $current) {
    Remove-Folder 'site-incoming' -MayStay
    Write-Host "This folder already holds the newest version, $build."
}
else {
    Switch-Site 'site-incoming' $build
    Write-Host "Fetched $build."
}
Remove-Folder 'download' -MayStay
exit 0
