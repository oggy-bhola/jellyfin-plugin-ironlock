param(
    [Parameter(Mandatory)][string]$JellyfinSource,
    [switch]$UpdateBaseline
)
$ErrorActionPreference = 'Stop'
$controllers = Join-Path $JellyfinSource 'Jellyfin.Api/Controllers'
if (!(Test-Path -LiteralPath $controllers)) { throw 'Jellyfin controller source not found.' }
$known = @('VideosController','AudioController','UniversalAudioController','DynamicHlsController',
    'HlsSegmentController','MediaInfoController','LibraryController','SubtitleController',
    'VideoAttachmentsController','TrickplayController','LiveTvController','SessionController','SyncPlayController')
$mediaRoutes = @('AudioController','UniversalAudioController','DynamicHlsController','HlsSegmentController',
    'VideosController','MediaInfoController','LibraryController','SubtitleController','VideoAttachmentsController',
    'TrickplayController','LiveTvController','SessionController','SyncPlayController')
# Images and lyric DTOs are file-like responses but do not provide restricted A/V playback.
$nonPlaybackFileControllers = @('PluginsController','LyricsController')
$producer = 'PhysicalFile\(|FileStreamResult|GetStaticFileResult|FileStream\(|SendFileAsync|\[Produces(VideoFile|AudioFile|PlaylistFile|File)'
$inventory = [ordered]@{}
foreach ($file in Get-ChildItem -LiteralPath $controllers -Filter '*.cs' | Sort-Object Name) {
    $name = $file.BaseName
    $text = Get-Content -LiteralPath $file.FullName -Raw
    if ($name -in $known -or $text -match $producer) {
        $routes = @(Get-Content -LiteralPath $file.FullName | ForEach-Object {
            if ($_ -match '^\s*\[Http(Get|Head|Post|Put|Delete|Patch)') { $_.Trim() }
        } | Sort-Object -Unique)
        $inventory[$name] = $routes
    }
}
$baseline = Join-Path $PSScriptRoot 'route-inventory-12.4.json'
$json = $inventory | ConvertTo-Json -Depth 8
if ($UpdateBaseline) {
    Set-Content -LiteralPath $baseline -Value $json -Encoding utf8NoBOM
    Write-Host 'Route inventory baseline updated. Review changes before accepting it.'
    exit 0
}
$expected = (Get-Content -LiteralPath $baseline -Raw | ConvertFrom-Json -AsHashtable) | ConvertTo-Json -Depth 8
$actual = ($json | ConvertFrom-Json -AsHashtable) | ConvertTo-Json -Depth 8
if ($expected -ne $actual) { throw 'Jellyfin route inventory changed. Review the new source before updating the baseline.' }
$mediaPatterns = @('FileStreamResult','FileStreamResponseHelpers','GetStaticFileResult','PhysicalFile','SendFileAsync','ProducesVideoFile','ProducesAudioFile','ProducesPlaylistFile')
$uncovered = [System.Collections.Generic.List[string]]::new()
foreach ($file in Get-ChildItem -LiteralPath $controllers -Filter '*.cs') {
    $source = Get-Content -LiteralPath $file.FullName -Raw
    if ($source -match ($mediaPatterns -join '|') -and $file.BaseName -notin $known -and $file.BaseName -notin $nonPlaybackFileControllers -and $file.BaseName -notmatch '^ItemsController$|^ImageController$') { $uncovered.Add($file.BaseName) }
    if ($file.BaseName -in $mediaRoutes -and $file.BaseName -notin $known) { $uncovered.Add($file.BaseName) }
}
if ($uncovered.Count) { throw ('Media-serving controllers require review and guard classification: ' + ($uncovered -join ', ')) }
Write-Host 'Route inventory matches the 12.4 baseline.'
