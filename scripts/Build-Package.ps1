param(
    [string]$DotNet = "dotnet",
    [string]$Repository = "",
    [string]$Tag = "v0.2.0.1",
    [switch]$NoRestore
)
$ErrorActionPreference = "Stop"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
if ($Tag -notmatch '^v(?<version>\d+\.\d+\.\d+\.\d+)$') { throw "Tag must be a four-part version such as v0.2.0.1." }
$version = $Matches.version
if ($version -ne "0.2.0.1") { throw "Update the package version before building a different release." }
if ($Repository -and $Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw "Invalid repository name." }
Push-Location $root
try {
    $buildArgs = @("build", "src/Jellyfin.Plugin.IronLock", "-c", "Release")
    if ($NoRestore) { $buildArgs += "--no-restore" }
    & $DotNet @buildArgs
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    $artifacts = Join-Path $root "artifacts"
    $stage = Join-Path $artifacts ("stage-" + [guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Force $stage | Out-Null
    Copy-Item "src/Jellyfin.Plugin.IronLock/bin/Release/net10.0/Jellyfin.Plugin.IronLock.dll" $stage
    $timestamp = [DateTime]::UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
    $meta = [ordered]@{
        guid = "b7f3c8e1-91a6-4d72-8b3e-5c0d6f2a1948"
        name = "IRON LOCK — Role-Based Library Access Control for Jellyfin"
        description = "Preview playback restrictions for Jellyfin Server 12.4. Custom message display depends on client support; review the compatibility and security notes before use."
        overview = "Jellyfin 12.4 playback restrictions with best-effort client messages"
        owner = "IRON LOCK contributors"
        category = "General"
        version = $version
        changelog = "Improved denial messages for compatible connected clients, simplified the admin page, and made denial headers safe for multiline messages."
        targetAbi = "12.4.0.0"
        timestamp = $timestamp
    }
    $meta | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $stage "meta.json") -Encoding utf8NoBOM
    $zip = Join-Path $artifacts "iron-lock_$version.zip"
    Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip -Force
    $checksum = (Get-FileHash $zip -Algorithm MD5).Hash.ToLowerInvariant()
    Set-Content (Join-Path $artifacts "iron-lock_$version.zip.md5sum") $checksum -Encoding ascii
    if ($Repository) {
        $manifest = [ordered]@{
            guid = $meta.guid
            name = $meta.name
            description = $meta.description
            overview = $meta.overview
            owner = $meta.owner
            category = $meta.category
            versions = @([ordered]@{
                version = $meta.version
                changelog = $meta.changelog
                targetAbi = $meta.targetAbi
                sourceUrl = "https://github.com/$Repository/releases/download/$Tag/iron-lock_$version.zip"
                checksum = $checksum
                timestamp = $timestamp
            })
        }
        ConvertTo-Json -InputObject @($manifest) -Depth 10 | Set-Content (Join-Path $artifacts "manifest.json") -Encoding utf8NoBOM
    }
    Write-Host "Package created at $zip"
} finally { Pop-Location }
