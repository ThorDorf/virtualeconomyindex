# Publishes the prepared build of virtualeconomyindex.com from a Windows computer, without GitHub Actions.
#
# - Uploads only files that differ from the list of the last publish (App_Data/deploy-manifest.txt, the same list
#   .github/workflows/deploy.yml uses) or have another size on the server. Without that list it uploads everything.
# - The files go to App_Data/deploy-incoming/ while the site runs. The site is offline only while they are moved into
#   place, and stays online when only content/ and wwwroot/ change.
# - The list is taken away before the first file moves and written back after the last one. A publish that stopped
#   halfway leaves no list, so the next one uploads everything.
# - The way back is to run the zip of the previous build again.
# - Uses explicit FTP over TLS with a verified certificate, through curl.exe (part of Windows 10 and 11). The login is
#   handed to curl on its standard input, never on a command line. When asked to, it is remembered on this computer,
#   encrypted by Windows for this Windows user, outside this folder.
# - Publishing never touches web.config on the server (it holds the database password), nor anything else in App_Data
#   except collected-history/, price history that the site only reads.
#   Only "Set marketplace keys", "Set posting keys" and "Stop all posts" change web.config: they add or replace their own
#   variables and nothing else.
param(
    [string]$SiteFolder = 'public_html',
    [string]$HealthAddress = 'https://virtualeconomyindex.com/health',
    [string]$CertificateFile = '',
    [int]$HealthSeconds = 180,
    [int]$PauseSeconds = 10,
    [string]$FtpServer = '',
    [System.Management.Automation.PSCredential]$Login = $null,
    [switch]$OnlyErrorLog,
    [switch]$SetMarketplaceKeys,
    [switch]$SetPostingKeys,
    [switch]$StopPosts,
    [switch]$SwitchOnEmail
)

$ErrorActionPreference = 'Stop'
# Only web.config is changed, nothing is published.
$onlySettings = $SetMarketplaceKeys -or $SetPostingKeys -or $StopPosts -or $SwitchOnEmail
$manifestPath = 'App_Data/deploy-manifest.txt'
$loginFile = if ($env:LOCALAPPDATA) { Join-Path $env:LOCALAPPDATA 'VirtualEconomyIndex-publish-login.xml' } else { '' }
# curl gets names relative to this folder and its options as UTF-8, so Danish letters in the path or password work.
Set-Location -LiteralPath $PSScriptRoot
$OutputEncoding = New-Object System.Text.UTF8Encoding $false
$curl = (Get-Command 'curl.exe', 'curl' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (-not $curl) { throw 'curl.exe was not found. It is part of Windows 10 and 11.' }
$curlVersion = [version]([regex]::Match("$(& $curl --disable --version)", 'curl (\d+\.\d+)').Groups[1].Value)
if ($curlVersion -lt [version]'7.75') { throw "curl $curlVersion is too old. Run Windows Update first, then start this again." }

function ConvertTo-CurlValue([string]$value) {
    return '"' + $value.Replace('\', '\\').Replace('"', '\"') + '"'
}

function ConvertTo-Address([string]$path) {
    $parts = $path.Split('/') | ForEach-Object { [Uri]::EscapeDataString($_) }
    return "ftp://$server/$($parts -join '/')"
}

# Runs curl with the given options (one per line of a curl configuration) and returns its exit code and its output.
# TLS is demanded on the command line, so a problem with the options on standard input can never switch it off.
function Invoke-Curl([string[]]$options, [int]$retries = 3) {
    $common = @(
        'silent', 'show-error', 'ftp-pasv', 'ssl-revoke-best-effort', 'connect-timeout = 30',
        "user = $(ConvertTo-CurlValue "${userName}:$password")"
    )
    if ($retries -gt 0) { $common += @("retry = $retries", 'retry-delay = 2') }
    # Not for publishing: a long row of moves sends no data and must not be cut off.
    if ($onlySettings) { $common += @('speed-limit = 1', 'speed-time = 60') }
    if ($CertificateFile) { $common += "cacert = $(ConvertTo-CurlValue $CertificateFile)" }
    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = (($common + $options) -join "`n") | & $curl --disable --ssl-reqd --config - 2>&1 | ForEach-Object { "$_" }
        return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = @($output) }
    }
    finally {
        $ErrorActionPreference = $previousPreference
    }
}

function Send-Files([object[]]$files) {
    $options = @('ftp-create-dirs')
    foreach ($file in $files) {
        $options += "upload-file = $(ConvertTo-CurlValue $file.Local)"
        $options += "url = $(ConvertTo-CurlValue (ConvertTo-Address "$SiteFolder/$($file.Remote)"))"
    }
    return Invoke-Curl $options
}

# Compares files with the server and returns, per remote path, "right" (same size as in the build), "wrong" (another
# size) or "missing" (the server said so). A path that could not be checked is not in the result.
function Get-ServerState([object[]]$files) {
    $options = @('head', 'write-out = "checked %{urlnum} %{response_code}\n"')
    foreach ($file in $files) { $options += "url = $(ConvertTo-CurlValue (ConvertTo-Address "$SiteFolder/$($file.Remote)"))" }
    $state = @{}
    $size = -1
    foreach ($line in (Invoke-Curl $options).Output) {
        if ($line -match '^Content-Length: (\d+)') { $size = [long]$Matches[1] }
        elseif ($line -match '^checked (\d+) (\d+)') {
            $file = $files[[int]$Matches[1]]
            if ($size -ge 0) { $state[$file.Remote] = if ($size -eq (Get-Item -LiteralPath $file.Local).Length) { 'right' } else { 'wrong' } }
            elseif ($Matches[2] -eq '550') { $state[$file.Remote] = 'missing' }
            $size = -1
        }
    }
    return $state
}

# Returns the files that a listing of their folder does not show with the right size. One listing answers for a whole
# folder, where asking file by file takes minutes. What a listing does not prove is asked file by file afterwards.
function Get-Unproven([object[]]$files) {
    $folders = @($files | ForEach-Object { if ($_.Remote.Contains('/')) { $_.Remote.Substring(0, $_.Remote.LastIndexOf('/') + 1) } else { '' } } | Select-Object -Unique)
    $options = @('write-out = "\nlisted %{urlnum}\n"')
    foreach ($folder in $folders) { $options += "url = $(ConvertTo-CurlValue "$(ConvertTo-Address "$SiteFolder/$folder")")" }
    $sizes = New-Object 'System.Collections.Generic.Dictionary[string,long]'
    $found = @()
    foreach ($line in (Invoke-Curl $options).Output) {
        # As Windows servers write it, and as others do.
        if ($line -match '^\d\d-\d\d-\d{2,4}\s+\d\d:\d\d(?:[AP]M)?\s+(\d+) (.+?)\r?$' -or $line -match '^-\S+\s+\d+\s+\S+\s+\S+\s+(\d+)\s+\w+\s+\d+\s+[\d:]+ (.+?)\r?$') {
            $found += [pscustomobject]@{ Name = $Matches[2]; Size = [long]$Matches[1] }
        }
        elseif ($line -match '^listed (\d+)') {
            foreach ($file in $found) { $sizes[$folders[[int]$Matches[1]] + $file.Name] = $file.Size }
            $found = @()
        }
    }
    return @($files | Where-Object { -not $sizes.ContainsKey($_.Remote) -or $sizes[$_.Remote] -ne (Get-Item -LiteralPath $_.Local).Length })
}

# Returns the files that are not known to be on the server with the size they have in the build.
function Get-WrongFiles([object[]]$files) {
    $state = Get-ServerState $files
    return @($files | Where-Object { $state[$_.Remote] -ne 'right' })
}

# Deletes files of the site folder and returns the ones that are still there. Windows can hold a file for a while after
# the site stopped, so it tries for about a minute.
function Remove-ServerFiles([string[]]$paths) {
    $left = $paths
    for ($attempt = 1; $attempt -le 6 -and $left.Count -gt 0; $attempt++) {
        if ($attempt -gt 1) { Start-Sleep -Seconds $PauseSeconds }
        # The star makes curl go on when the file is not there. The listing runs after the deletes.
        $options = @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only')
        foreach ($path in $paths) { $options += "quote = $(ConvertTo-CurlValue "*DELE $SiteFolder/$path")" }
        $names = @((Invoke-Curl $options).Output | ForEach-Object { $_.Trim() })
        # A listing without web.config is no listing, so it proves nothing.
        if ($names -contains 'web.config') { $left = @($paths | Where-Object { $names -contains $_ }) }
    }
    return $left
}

# Moves uploaded files from the incoming folder into place and returns the ones that did not move. The old file is
# deleted only while its new version is known to be whole in the incoming folder. A file counts as moved only when the
# server says it has left the incoming folder: an old file that is still in use can have the same size as the new one.
function Move-IntoPlace([object[]]$files) {
    $left = $files
    for ($attempt = 1; $attempt -le 6 -and $left.Count -gt 0; $attempt++) {
        if ($attempt -gt 1) {
            Write-Host "  $($left.Count) files are not in place yet, trying again."
            Start-Sleep -Seconds $PauseSeconds
        }
        $notMoved = @()
        for ($start = 0; $start -lt $left.Count; $start += 50) {
            $batch = @($left[$start..([Math]::Min($start + 50, $left.Count) - 1)])
            $incoming = @($batch | ForEach-Object { ConvertTo-Incoming $_ })
            $before = Get-ServerState $incoming
            $options = @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only')
            foreach ($folder in @(Get-Folders $batch) + $asideFolder) { $options += "quote = $(ConvertTo-CurlValue "*MKD $SiteFolder/$folder")" }
            foreach ($file in $batch) {
                if ($before["$incomingFolder/$($file.Remote)"] -ne 'right') { continue }
                if ($attempt -gt 1) {
                    # Windows does not delete a program file that a process still holds, but lets it be renamed.
                    $script:asideCount++
                    $options += "quote = $(ConvertTo-CurlValue "*RNFR $SiteFolder/$($file.Remote)")"
                    $options += "quote = $(ConvertTo-CurlValue "*RNTO $SiteFolder/$asideFolder/$runStamp-$asideCount-$($file.Remote.Split('/')[-1])")"
                }
                $options += "quote = $(ConvertTo-CurlValue "*DELE $SiteFolder/$($file.Remote)")"
                $options += "quote = $(ConvertTo-CurlValue "*RNFR $SiteFolder/$incomingFolder/$($file.Remote)")"
                $options += "quote = $(ConvertTo-CurlValue "*RNTO $SiteFolder/$($file.Remote)")"
            }
            # Without retries: curl would repeat the deletes of files that were moved already.
            $null = Invoke-Curl $options 0
            $after = Get-ServerState $incoming
            $inPlace = Get-ServerState $batch
            foreach ($file in $batch) {
                $hasLeft = $after["$incomingFolder/$($file.Remote)"] -eq 'missing'
                if ($hasLeft -and $inPlace[$file.Remote] -eq 'right') { continue }
                $notMoved += $file
                if ($hasLeft -and $inPlace.ContainsKey($file.Remote)) { $null = Send-Files @(ConvertTo-Incoming $file) }
            }
        }
        $left = $notMoved
    }
    return $left
}

# Deletes the old program files that were renamed because a process held them. What is still held waits for the next publish.
function Remove-Aside {
    $listing = Invoke-Curl @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/$asideFolder/")", 'list-only')
    $names = @($listing.Output | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^\d{14}-\d+-' })
    $options = @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only')
    foreach ($name in $names) { $options += "quote = $(ConvertTo-CurlValue "*DELE $SiteFolder/$asideFolder/$name")" }
    $options += "quote = $(ConvertTo-CurlValue "*RMD $SiteFolder/$asideFolder")"
    $null = Invoke-Curl $options
}

function ConvertTo-Incoming([object]$file) {
    return [pscustomobject]@{ Local = $file.Local; Remote = "$incomingFolder/$($file.Remote)" }
}

# Every folder that the files are in, a parent before its subfolders.
function Get-Folders([object[]]$files) {
    return @($files | ForEach-Object {
        $parts = $_.Remote.Split('/')
        for ($depth = 1; $depth -lt $parts.Count; $depth++) { $parts[0..($depth - 1)] -join '/' }
    } | Select-Object -Unique | Sort-Object -Property Length)
}

# Writes "error log.txt" in this folder: which program files the server lacks, and the end of the newest log that the
# site wrote while it started. Passwords, keys and the login are taken out. It changes nothing on the server.
function Save-ErrorLog([object[]]$files) {
    $report = @("$buildName, $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), the site answers $(Get-HealthStatus)", '')
    $rootFiles = @($files | Where-Object { $_.Remote -notlike '*/*' })
    $state = Get-ServerState $rootFiles
    $different = @($rootFiles | Where-Object { $state[$_.Remote] -ne 'right' })
    $report += "Program files that differ on the server: $($different.Count) of $($rootFiles.Count)"
    $report += @($different | ForEach-Object { "  $($_.Remote): $(if ($state[$_.Remote]) { $state[$_.Remote] } else { 'could not be checked' })" })

    $listing = Invoke-Curl @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only')
    $known = @($rootFiles | ForEach-Object { $_.Remote })
    $extra = @($listing.Output | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '\.(dll|exe|json|config|htm)$' -and $known -notcontains $_ })
    $report += "Program files on the server that this build does not have: $($extra -join ', ')"

    $logs = Invoke-Curl @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/App_Data/logs/")", 'list-only')
    # The name holds the start time (stdout_yyyyMMddHHmmss_process.log), so the last name is the newest log.
    $newest = $logs.Output | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^stdout.*\.log$' } | Sort-Object | Select-Object -Last 1
    $report += @('', "Newest log: $newest")
    # A stopped publish starts no program, so the newest log can be days old. Three hours cover the server's own time zone.
    if ("$newest" -match '_(\d{14})_' -and $Matches[1] -lt (Get-Date).ToUniversalTime().AddHours(-3).ToString('yyyyMMddHHmmss')) {
        $report += 'This log is OLDER than this publish. It says nothing about what went wrong now.'
    }
    if ($newest) {
        Remove-Item -Path 'site-log.txt' -ErrorAction SilentlyContinue
        $null = Invoke-Curl @("url = $(ConvertTo-CurlValue (ConvertTo-Address "$SiteFolder/App_Data/logs/$newest"))", 'output = "site-log.txt"')
        if (Test-Path 'site-log.txt') {
            $lines = @(Get-Content -LiteralPath 'site-log.txt' -Encoding UTF8 -Tail 200)
            $report += @($lines | ForEach-Object {
                ($_ -replace '(?i)(pass\w*|pwd|\w*key|secret|token|user ?id|user ?name|uid|server|host)(["'']?\s*[=:]\s*["'']?)[^;,\s"'']+', '$1$2(removed)').Replace($password, '(removed)').Replace($userName, '(removed)')
            })
            Remove-Item -Path 'site-log.txt'
        }
    }
    $report | Set-Content -LiteralPath 'error log.txt' -Encoding UTF8
    Write-Host 'The reason is in the file "error log.txt" in this folder. Send that file to Claude. Passwords are taken out.' -ForegroundColor Yellow
}

# Asks for one value until it looks right. Returns nothing when none is entered.
function Read-Key($key) {
    for ($attempt = 1; $true; $attempt++) {
        # What is no secret is shown while typing.
        if ($key.Visible) { $value = "$(Read-Host "  $($key.Text)")".Trim() }
        else { $value = (New-Object System.Management.Automation.PSCredential('key', (Read-Host "  $($key.Text)" -AsSecureString))).GetNetworkCredential().Password.Trim() }
        if ($value -match $key.Pattern) { return $value }
        # A line break copied along with the key before can answer this question with nothing, so ask once more.
        if (-not $value -and ($attempt -ge 2 -or $key.First)) { return }
        Write-Host "  That does not look like a $($key.Text) ($($value.Length) characters). Copy it again, or press Enter to stop." -ForegroundColor Yellow
    }
}

function Set-MarketplaceKeys {
    Write-Host 'Paste each key (right-click pastes, one star for each character). Press Enter without a key to stop.'
    # The switch goes with the keys: a connector that is on without a key only fails.
    $values = [ordered]@{ 'CONNECTORS__DMARKET__ENABLED' = 'true' }
    foreach ($key in @(
        @{ Name = 'CONNECTORS__DMARKET__APIKEY'; Text = 'DMarket public key'; Pattern = '^[0-9a-fA-F]{64}$' },
        @{ Name = 'CONNECTORS__DMARKET__APISECRET'; Text = 'DMarket secret key'; Pattern = '^([0-9a-fA-F]{64}|[0-9a-fA-F]{128})$' })) {
        $values[$key.Name] = Read-Key $key
        if (-not $values[$key.Name]) { Write-Host 'No key was entered. Nothing was changed.'; return }
    }
    Save-Values $values
}

# A channel is switched on only when all its keys were entered.
function Set-PostingKeys {
    Write-Host 'Saving keys here STARTS the automatic posts on that channel. "Stop all posts" stops them again.' -ForegroundColor Yellow
    Write-Host 'Right-click pastes. Press Enter at the first question of a channel to skip it.'
    $values = [ordered]@{}
    foreach ($channel in @(
        @{ Name = 'Bluesky'; Keys = @(
            @{ Name = 'Handle'; Text = 'Bluesky name, such as example.bsky.social'; Pattern = '^[a-zA-Z0-9-]+(\.[a-zA-Z0-9-]+)+$'; First = $true; Visible = $true },
            @{ Name = 'ApplicationPassword'; Text = 'Bluesky app password'; Pattern = '^[a-z0-9]{4}(-[a-z0-9]{4}){3}$' }) },
        @{ Name = 'Telegram'; Keys = @(
            @{ Name = 'BotToken'; Text = 'Telegram bot token'; Pattern = '^\d+:[\w-]{30,}$'; First = $true },
            @{ Name = 'ChannelIdentifier'; Text = 'Telegram channel, starts with @'; Pattern = '^@\w{5,}$'; Visible = $true }) },
        @{ Name = 'Discord'; Keys = @(
            @{ Name = 'WebhookUrl'; Text = 'Discord webhook address'; Pattern = '^https://discord\.com/api/webhooks/\d+/[\w-]+$'; First = $true }) },
        @{ Name = 'X'; Keys = @(
            @{ Name = 'ConsumerKey'; Text = 'X consumer key'; Pattern = '^\w{15,}$'; First = $true },
            @{ Name = 'ConsumerSecret'; Text = 'X consumer secret'; Pattern = '^\w{30,}$' },
            @{ Name = 'AccessToken'; Text = 'X access token'; Pattern = '^\d+-\w{20,}$' },
            @{ Name = 'AccessTokenSecret'; Text = 'X access token secret'; Pattern = '^\w{30,}$' }) })) {
        $prefix = "Distribution__Channels__$($channel.Name)__"
        $entered = [ordered]@{}
        foreach ($key in $channel.Keys) {
            $value = Read-Key $key
            if (-not $value) { break }
            $entered["$prefix$($key.Name)"] = $value
        }
        if ($entered.Count -lt $channel.Keys.Count) { Write-Host "  $($channel.Name) is skipped and stays as it was."; continue }
        foreach ($name in $entered.Keys) { $values[$name] = $entered[$name] }
        $values["${prefix}Enabled"] = 'true'
    }
    if ($values.Count -eq 0) { Write-Host 'No key was entered. Nothing was changed.'; return }
    $values['Distribution__Enabled'] = 'true'
    Save-Values $values
}

# Saves the Resend key and switches on signing in, price alerts and the weekly email, all at once.
# The site does not start with these switches on and a key missing, so they are written together.
function Set-EmailKey {
    Write-Host 'This switches on signing in, price alerts and the weekly email.' -ForegroundColor Yellow
    Write-Host 'First publish the newest version, and see that Resend says "Verified" for virtualeconomyindex.com.'
    $key = Read-Key @{ Text = 'Resend API key, starts with re_'; Pattern = '^re_\w{16,}$'; First = $true }
    if (-not $key) { Write-Host 'No key was entered. Nothing was changed.'; return }
    # Signs the unsubscribe links. Made once and then kept: with another one the links in emails already sent stop working.
    $random = New-Object byte[] 32
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $generator.GetBytes($random) } finally { $generator.Dispose() }
    Save-Values ([ordered]@{
        'Email__Resend__ApiKey' = $key
        'Newsletter__UnsubscribeTokenSecret' = [BitConverter]::ToString($random).Replace('-', '')
        'Email__Provider' = 'Resend'
        'Notifications__Channels__Email__Enabled' = 'true'
        'Features__Accounts' = 'true'
        'Features__Alerts' = 'true'
        'Features__Newsletter' = 'true'
    }) -Keep 'Newsletter__UnsubscribeTokenSecret'
}

# Writes values into web.config on the server, as deploy.yml does with the GitHub secrets.
# web.config is worked on in a temporary folder of this Windows user, which is always deleted again. The old file is kept
# on the server in App_Data, which the web server never hands out, and is put back when the site does not come up.
# A name in $Keep is written only when the server has no value for it yet.
function Save-Values($values, [string[]]$Keep = @()) {
    if ((Get-HealthStatus) -ne '200') {
        throw 'The site does not answer 200 now, so a mistake could not be noticed. Nothing was changed. If this started when the window was closed while keys were being saved: in the simply.com File Manager, copy App_Data/web.config.previous over web.config in public_html.'
    }
    $folder = Join-Path ([IO.Path]::GetTempPath()) "vei-$([Guid]::NewGuid().ToString('N'))"
    Get-ChildItem -Path ([IO.Path]::GetTempPath()) -Directory -Filter 'vei-*' | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    $null = New-Item -ItemType Directory -Path $folder
    Push-Location -LiteralPath $folder
    $restore = $false
    try {
        $null = Invoke-Curl @("url = $(ConvertTo-CurlValue (ConvertTo-Address "$SiteFolder/web.config"))", 'output = "old.config"')
        if (-not (Test-Path 'old.config')) { throw 'web.config could not be read. Nothing was changed.' }
        $document = New-Object System.Xml.XmlDocument
        $document.XmlResolver = $null
        $document.PreserveWhitespace = $true
        $document.Load((Join-Path $folder 'old.config'))
        $container = @($document.SelectNodes('//aspNetCore/environmentVariables'))
        if ($container.Count -ne 1 -or -not $container[0].SelectSingleNode("environmentVariable[@name='ConnectionStrings__VirtualEconomyIndex']")) {
            throw 'web.config on the server does not look as expected. Nothing was changed.'
        }
        foreach ($name in $values.Keys) {
            if ($Keep -contains $name -and @($container[0].SelectNodes('environmentVariable') | Where-Object { $_.GetAttribute('name') -eq $name }).Count) { continue }
            foreach ($existing in @($container[0].SelectNodes('environmentVariable') | Where-Object { $_.GetAttribute('name') -eq $name })) {
                $null = $container[0].RemoveChild($existing)
            }
            $variable = $document.CreateElement('environmentVariable')
            $variable.SetAttribute('name', $name)
            $variable.SetAttribute('value', $values[$name])
            $null = $container[0].AppendChild($variable)
        }
        $settings = New-Object System.Xml.XmlWriterSettings
        $settings.Encoding = New-Object System.Text.UTF8Encoding $false
        $writer = [System.Xml.XmlWriter]::Create((Join-Path $folder 'new.config'), $settings)
        try { $document.Save($writer) } finally { $writer.Dispose() }

        if (-not (Send-Exactly 'old.config' 'App_Data/web.config.previous')) { throw 'The copy of the old web.config could not be stored. Nothing was changed.' }
        Write-Host 'Saving. Do not close this window until it says it is done.'
        $restore = $true
        if ((Send-Exactly 'new.config' 'web.config') -and (Wait-ForHealth) -eq '200') {
            $restore = $false
            Write-Host "Done. Saved: $($values.Keys -join ', ')." -ForegroundColor Green
        }
    }
    finally {
        # Also runs after an error or Ctrl+C.
        if ($restore) {
            if (Send-Exactly 'old.config' 'web.config') {
                Write-Host 'Nothing was saved: the site did not come up with it, so the old web.config is back. Send Claude a picture of this window.' -ForegroundColor Yellow
            }
            else {
                Write-Host 'The old web.config could not be put back. In the simply.com File Manager, copy App_Data/web.config.previous over web.config in public_html. Send Claude a picture of this window.' -ForegroundColor Red
            }
        }
        Pop-Location
        for ($attempt = 1; $attempt -le 5 -and (Test-Path -LiteralPath $folder); $attempt++) {
            if ($attempt -gt 1) { Start-Sleep -Seconds 1 }
            Remove-Item -LiteralPath $folder -Recurse -Force -ErrorAction SilentlyContinue
        }
        if (Test-Path -LiteralPath $folder) { Write-Host "Delete this folder by hand, it holds passwords: $folder" -ForegroundColor Yellow }
    }
}

# Uploads one small file and reads it back. Returns whether the server holds exactly the same bytes.
function Send-Exactly([string]$local, [string]$remote) {
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        $null = Send-Files @([pscustomobject]@{ Local = $local; Remote = $remote })
        Remove-Item -Path 'check.config' -ErrorAction SilentlyContinue
        $null = Invoke-Curl @("url = $(ConvertTo-CurlValue (ConvertTo-Address "$SiteFolder/$remote"))", 'output = "check.config"')
        if ((Test-Path 'check.config') -and (Get-FileHash 'check.config').Hash -eq (Get-FileHash $local).Hash) { return $true }
        Start-Sleep -Seconds $PauseSeconds
    }
    return $false
}

# Collected price history is not public, so "Publish newest" cannot fetch it. It comes as a zip file that is only downloaded:
# into the Downloads folder or this folder. A file in it that is newer than what this folder has goes into the folder site
# and is uploaded with the version. An unreadable zip file, such as a stopped download, is named and skipped.
function Import-PriceHistory {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $folders = @($PSScriptRoot)
    if ($env:USERPROFILE) { $folders += Join-Path $env:USERPROFILE 'Downloads' }
    # Windows knows where Downloads is when it was moved to another disk.
    $moved = (Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders' -ErrorAction SilentlyContinue).'{374DE290-123F-4565-9164-39C4925E467B}'
    if ($moved) { $folders += [Environment]::ExpandEnvironmentVariables($moved) }
    $target = Join-Path $PSScriptRoot 'site/App_Data/collected-history'
    $taken = 0
    foreach ($zip in @($folders | Select-Object -Unique | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Get-ChildItem -LiteralPath $_ -File } | Where-Object { $_.Name -like 'virtualeconomyindex-price-history*.zip' })) {
        try {
            $archive = [IO.Compression.ZipFile]::OpenRead($zip.FullName)
            try {
                foreach ($entry in $archive.Entries) {
                    if ($entry.FullName -notmatch '^collected-history/([\w-]+\.txt\.gz)$') { continue }
                    $file = Join-Path $target $Matches[1]
                    if ((Test-Path -LiteralPath $file) -and (Get-Item -LiteralPath $file).LastWriteTime -ge $entry.LastWriteTime.DateTime) { continue }
                    $null = [IO.Directory]::CreateDirectory($target)
                    # Written beside it first, so a damaged zip file never leaves half a file.
                    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, "$file.new", $true)
                    Move-Item -LiteralPath "$file.new" -Destination $file -Force
                    (Get-Item -LiteralPath $file).LastWriteTime = $entry.LastWriteTime.DateTime
                    $taken++
                }
            }
            finally { $archive.Dispose() }
        }
        catch { Write-Host "The price history in $($zip.Name) could not be read; download it again. This version is published without it." -ForegroundColor Yellow }
    }
    if (Test-Path -LiteralPath $target) { Get-ChildItem -LiteralPath $target -Filter '*.new' | Remove-Item -Force }
    if ($taken -gt 0) { Write-Host "Price history: $taken newer files found, they are published too." }
}

# Waits until the site answers 200 six times in a row or the time is up, and returns the last answer. One 200 is not
# enough: the version from before the change can still answer for a moment.
function Wait-ForHealth {
    $deadline = (Get-Date).AddSeconds($HealthSeconds)
    $good = 0
    do {
        Start-Sleep -Seconds $PauseSeconds
        $status = Get-HealthStatus
        $good = if ($status -eq '200') { $good + 1 } else { 0 }
        Write-Host "  $(Get-Date -Format 'HH:mm:ss') the site answered $status"
    } while ($good -lt 6 -and (Get-Date) -lt $deadline)
    return $(if ($good -ge 6) { '200' } else { "not steadily ($status)" })
}

function Get-HealthStatus {
    $status = & $curl --disable --silent --ssl-revoke-best-effort --location --max-time 20 --output 'health.txt' --write-out '%{http_code}' $HealthAddress
    return "$status"
}

if (-not (Test-Path 'site/VirtualEconomyIndex.Web.dll')) {
    throw 'The folder "site" is missing. Extract the whole zip file first and run the script from the extracted folder.'
}

$buildName = "$(Get-Content -LiteralPath 'build.txt' -TotalCount 1)".Trim()
if ($buildName -like 'unfinished*' -and -not $OnlyErrorLog -and -not $onlySettings) { throw 'This folder holds half of a version, because "Publish newest" was cut off. Double-click "Publish newest" again. Nothing was changed.' }
# A folder per build, so what an interrupted publish left there is never taken for a file of another build.
$incomingFolder = "App_Data/deploy-incoming/$buildName"
$asideFolder = 'App_Data/deploy-old'
$runStamp = Get-Date -Format 'yyyyMMddHHmmss'
$asideCount = 0
if (-not $OnlyErrorLog -and -not $onlySettings) { Write-Host "This publishes: $buildName" }

$rememberLogin = $false
if (-not $Login -and $loginFile -and (Test-Path -LiteralPath $loginFile)) {
    $saved = Import-Clixml -LiteralPath $loginFile
    $FtpServer = $saved.Server
    $Login = $saved.Login
    Write-Host 'Using the login remembered on this computer. Double-click "Forget login" to remove it.'
}
if (-not $Login) {
    Write-Host 'Type the FTP login of virtualeconomyindex.com (simply.com control panel).'
    $FtpServer = Read-Host 'FTP server'
    $enteredName = Read-Host 'FTP user name'
    $enteredPassword = Read-Host 'FTP password (right-click to paste, one star for each character)' -AsSecureString
    $Login = New-Object System.Management.Automation.PSCredential($enteredName.Trim(), $enteredPassword)
    $rememberLogin = $loginFile -and (Read-Host 'Remember the login on this computer, encrypted by Windows? (y/N)').Trim() -eq 'y'
}
$server = $FtpServer.Trim() -replace '^ftps?://', '' -replace '/.*$', ''
$userName = $Login.UserName
$password = $Login.GetNetworkCredential().Password
if (-not $server -or -not $password) { throw 'The FTP server or the password is empty. Nothing was changed.' }

Write-Host "$(if (-not $onlySettings) { 'Step 1 of 4: ' })checking the login and the folder. Nothing is changed yet."
$listing = Invoke-Curl @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only')
$names = @($listing.Output | ForEach-Object { $_.Trim() })
# The listing decides, not curl's exit code: some Windows versions of curl report an error after a complete transfer.
if ($names -notcontains 'web.config') {
    Write-Host ($listing.Output -join "`n")
    throw "The login did not work, or the folder $SiteFolder does not hold the site. Nothing was changed. If a remembered login is wrong, double-click ""Forget login"" first."
}
if ($rememberLogin) {
    [pscustomobject]@{ Server = $FtpServer; Login = $Login } | Export-Clixml -LiteralPath $loginFile
    Write-Host '  the login works and is remembered on this computer.'
}
if ($onlySettings) {
    if ($SetMarketplaceKeys) { Set-MarketplaceKeys }
    elseif ($SetPostingKeys) { Set-PostingKeys }
    elseif ($SwitchOnEmail) { Set-EmailKey }
    else { Save-Values ([ordered]@{ 'Distribution__Enabled' = 'false' }) }
    exit 0
}
$startedAt = Get-Date
$wasHealthy = (Get-HealthStatus) -eq '200'

if (-not $OnlyErrorLog) { Import-PriceHistory }
$root = (Join-Path $PSScriptRoot 'site').TrimEnd('\', '/')
$files = @(Get-ChildItem -LiteralPath $root -Recurse -File | ForEach-Object {
    $relative = $_.FullName.Substring($root.Length + 1).Replace('\', '/')
    [pscustomobject]@{ Local = "site/$relative"; Remote = $relative }
} | Where-Object { $_.Remote -ne 'web.config' -and ($_.Remote -notlike 'App_Data/*' -or $_.Remote -like 'App_Data/collected-history/*') })
if ($files.Count -lt 600) { throw "Only $($files.Count) files were found in the folder site. Extract the whole zip file again. Nothing was changed." }

if ($OnlyErrorLog) {
    Save-ErrorLog $files
    exit 0
}

# What the last publish put on the server: one line per file, "<sha256> <path>", and one line "build: <name>".
Remove-Item -Path 'list-old.txt', 'list-new.txt' -ErrorAction SilentlyContinue
$null = Invoke-Curl @("url = $(ConvertTo-CurlValue (ConvertTo-Address "$SiteFolder/$manifestPath"))", "output = $(ConvertTo-CurlValue 'list-old.txt')")
$oldHashes = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$previousBuild = ''
if (Test-Path 'list-old.txt') {
    foreach ($line in [IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'list-old.txt'))) {
        # The list of a site that does not work is not trusted: then every file is uploaded.
        if ($line -match '^([0-9a-f]{64}) (.+)$') { if ($wasHealthy) { $oldHashes[$Matches[2]] = $Matches[1] } }
        elseif ($line -match '^build: (.+)$') { $previousBuild = $Matches[1] }
    }
}
$newLines = @("build: $buildName")
$changed = @()
$unchanged = @()
foreach ($file in $files) {
    $hash = (Get-FileHash -LiteralPath $file.Local -Algorithm SHA256).Hash.ToLowerInvariant()
    $newLines += "$hash $($file.Remote)"
    if ($oldHashes.ContainsKey($file.Remote) -and $oldHashes[$file.Remote] -ceq $hash) { $unchanged += $file } else { $changed += $file }
}
if ($unchanged.Count -gt 0) {
    # A file the list calls unchanged can still have been lost or cut short on the server.
    $unproven = @(Get-Unproven $unchanged)
    if ($unproven.Count -gt 0) { Write-Host "  asking the server about $($unproven.Count) files one by one." }
    for ($start = 0; $start -lt $unproven.Count; $start += 50) {
        $changed += @(Get-WrongFiles @($unproven[$start..([Math]::Min($start + 50, $unproven.Count) - 1)]))
    }
}

Write-Host "Step 2 of 4: uploading $($changed.Count) of $($files.Count) files beside the site, which keeps running."
# curl can report success for a file that arrived cut short, so every size is compared with the build afterwards and
# the wrong files are sent again.
$toSend = @($changed | ForEach-Object { ConvertTo-Incoming $_ })
for ($round = 1; $round -le 6 -and $toSend.Count -gt 0; $round++) {
    $wrong = @()
    for ($start = 0; $start -lt $toSend.Count; $start += 50) {
        $batch = @($toSend[$start..([Math]::Min($start + 50, $toSend.Count) - 1)])
        $null = Send-Files $batch
        $wrong += @(Get-WrongFiles $batch)
        Write-Host "  $([Math]::Min($start + 50, $toSend.Count)) of $($toSend.Count)"
    }
    $toSend = $wrong
    if ($toSend.Count -gt 0) { Write-Host "  $($toSend.Count) files did not arrive whole and are sent again." }
}
if ($toSend.Count -gt 0) { throw 'Some files could not be uploaded. The site was not changed. Run this again.' }

$needsOffline = -not $wasHealthy -or @($changed | Where-Object { $_.Remote -notlike 'content/*' -and $_.Remote -notlike 'wwwroot/*' -and $_.Remote -notlike 'App_Data/collected-history/*' }).Count -gt 0
Write-Host "Step 3 of 4: moving the files into place$(if ($needsOffline) { '. The site is offline for a moment' })."
try {
    if ($needsOffline) {
        $offlinePage = @([pscustomobject]@{ Local = 'app_offline.htm'; Remote = 'app_offline.htm' })
        $result = Send-Files $offlinePage
        if (@(Get-WrongFiles $offlinePage).Count -gt 0) { throw "The offline page could not be uploaded: $($result.Output -join ' ')" }
        # Windows notices the offline page at the next request, and then lets go of the program files.
        Write-Host "  the site answered $(Get-HealthStatus) (503 is expected here)"
        Start-Sleep -Seconds $PauseSeconds
        if (@(Remove-ServerFiles @('msquic.dll')).Count -gt 0) { throw 'msquic.dll could not be deleted on the server. Run this again.' }
    }
    if ($changed.Count -gt 0) {
        $null = Invoke-Curl @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only', "quote = $(ConvertTo-CurlValue "*DELE $SiteFolder/$manifestPath")")
        $notMoved = @(Move-IntoPlace $changed)
        if ($notMoved.Count -gt 0) {
            Save-ErrorLog $files
            throw "These files could not be replaced: $(($notMoved | Select-Object -First 5 | ForEach-Object { $_.Remote }) -join ', '). Run this again; it starts over safely."
        }
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'list-new.txt'), ($newLines -join "`n") + "`n", (New-Object System.Text.UTF8Encoding $false))
        $null = Send-Files @([pscustomobject]@{ Local = 'list-new.txt'; Remote = $manifestPath })
        $options = @("url = $(ConvertTo-CurlValue "ftp://$server/$SiteFolder/")", 'list-only')
        $emptyFolders = @(Get-Folders @($changed | ForEach-Object { ConvertTo-Incoming $_ }) | Where-Object { $_ -ne 'App_Data' })
        [array]::Reverse($emptyFolders)
        foreach ($folder in $emptyFolders) { $options += "quote = $(ConvertTo-CurlValue "*RMD $SiteFolder/$folder")" }
        $null = Invoke-Curl $options
    }
}
finally {
    if ($needsOffline -and @(Remove-ServerFiles @('app_offline.htm')).Count -gt 0) {
        Write-Host 'Could not delete app_offline.htm. Delete it by hand in public_html in the simply.com File Manager.' -ForegroundColor Yellow
    }
}

$uploadedAt = Get-Date
Write-Host 'Step 4 of 4: waiting for the site to answer.'
$deadline = $uploadedAt.AddSeconds($HealthSeconds)
do {
    $status = Get-HealthStatus
    Write-Host "  $(Get-Date -Format 'HH:mm:ss') the site answered $status"
    if ($status -eq '200') { break }
    Start-Sleep -Seconds $PauseSeconds
} while ((Get-Date) -lt $deadline)

Remove-Aside
if ($status -eq '200') {
    Write-Host "Done. The site is live with $buildName, after $([Math]::Round(((Get-Date) - $startedAt).TotalMinutes, 1)) minutes." -ForegroundColor Green
    exit 0
}

Write-Host "The files are in place, but the site answers $status." -ForegroundColor Yellow
Save-ErrorLog $files
if ($wasHealthy -and $previousBuild -and $previousBuild -ne $buildName) {
    Write-Host "To go back now, run ""Publish site"" from this earlier zip: $previousBuild" -ForegroundColor Yellow
}
exit 1
