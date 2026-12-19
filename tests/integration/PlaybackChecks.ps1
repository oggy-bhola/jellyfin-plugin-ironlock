param(
    [Parameter(Mandatory)][uri]$Server,
    [Parameter(Mandatory)][string]$RestrictedItemId,
    [Parameter(Mandatory)][string]$OpenItemId,
    [Parameter(Mandatory)][string]$AllowedToken,
    [Parameter(Mandatory)][string]$DeniedToken
)
$ErrorActionPreference = 'Stop'
$base = $Server.AbsoluteUri.TrimEnd('/')
$allowed = @{ Authorization = 'MediaBrowser Client="IronLockTest", Device="Test", DeviceId="allowed", Version="1.0", Token="' + $AllowedToken + '"' }
$denied = @{ Authorization = 'MediaBrowser Client="Jellyfin Web", Device="Test", DeviceId="spoofed", Version="1.0", Token="' + $DeniedToken + '"' }
$failures = [System.Collections.Generic.List[string]]::new()
function Check-Status($label, $path, $headers, $expected) {
    try {
        $r = Invoke-WebRequest -Uri ($base + '/' + $path) -Headers $headers -Method Get -SkipHttpErrorCheck -TimeoutSec 30
        if ([int]$r.StatusCode -notin $expected) {
            $failures.Add("$label returned $($r.StatusCode)")
        }
        Write-Host "$label $($r.StatusCode)"
    } catch {
        $failures.Add("$label request failed")
        Write-Host "$label request failed"
    }
}
Check-Status 'Metadata visible' "Items/$RestrictedItemId" $denied @(200)
Check-Status 'Restricted playback info' "Items/$RestrictedItemId/PlaybackInfo" $denied @(403)
Check-Status 'Restricted stream' "Videos/$RestrictedItemId/stream?static=true" $denied @(403)
Check-Status 'Restricted stream case' "vIdEoS/$RestrictedItemId/StReAm?static=true" $denied @(403)
Check-Status 'Restricted download' "Items/$RestrictedItemId/Download" $denied @(403)
Check-Status 'Restricted file' "Items/$RestrictedItemId/File" $denied @(403)
Check-Status 'Restricted HLS playlist' "Videos/$RestrictedItemId/master.m3u8?mediaSourceId=$RestrictedItemId" $denied @(403)
Check-Status 'Restricted HLS segment' "Videos/$RestrictedItemId/hls1/test/0.ts?mediaSourceId=$RestrictedItemId" $denied @(403)
Check-Status 'Legacy HLS segment' "Videos/$RestrictedItemId/hls/test/0.ts" $denied @(403)
Check-Status 'Alternate source' "Videos/$OpenItemId/stream?static=true&mediaSourceId=$RestrictedItemId" $denied @(403)
$parameters = [uri]::EscapeDataString(";;$RestrictedItemId;true")
Check-Status 'Legacy parameter source' "Videos/$OpenItemId/stream?params=$parameters" $denied @(403)
Check-Status 'Live stream handle' "Videos/$OpenItemId/stream?liveStreamId=test" $denied @(403)
Check-Status 'Authorized stream' "Videos/$RestrictedItemId/stream?static=true" $allowed @(200,206)
Check-Status 'Authorized download' "Items/$RestrictedItemId/Download" $allowed @(200,206)
Check-Status 'Open stream' "Videos/$OpenItemId/stream?static=true" $denied @(200,206)
Check-Status 'Non-admin settings' 'IronLock/State' $denied @(403)
Check-Status 'Unauthenticated stream' "Videos/$RestrictedItemId/stream?static=true" @{} @(401,403)
Check-Status 'Legacy route' "emby/Videos/$RestrictedItemId/stream?static=true" $denied @(403,404)
Check-Status 'API key query' "Videos/$RestrictedItemId/stream?static=true&ApiKey=$DeniedToken" @{} @(401,403)
if ($failures.Count) { throw ($failures -join '; ') }
Write-Host 'All selected integration checks passed.'
