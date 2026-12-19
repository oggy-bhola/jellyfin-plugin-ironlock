param(
    [Parameter(Mandatory)][uri]$Server,
    [Parameter(Mandatory)][string]$RestrictedItemId,
    [Parameter(Mandatory)][string]$TestUserId,
    [Parameter(Mandatory)][string]$AdminToken,
    [Parameter(Mandatory)][string]$TestUserToken,
    [switch]$ApplyToDisposableServer
)
if (!$ApplyToDisposableServer) { throw 'This test changes settings. Use only on a disposable server and pass -ApplyToDisposableServer.' }
$ErrorActionPreference = 'Stop'
$base = $Server.AbsoluteUri.TrimEnd('/')
$admin = @{ Authorization = 'MediaBrowser Token="' + $AdminToken + '"' }
$user = @{ Authorization = 'MediaBrowser Token="' + $TestUserToken + '"'; Range = 'bytes=0-15' }
$state = Invoke-RestMethod "$base/IronLock/State" -Headers $admin
$original = $state.config | ConvertTo-Json -Depth 50
function Save-Config($json) {
    Invoke-RestMethod "$base/IronLock/Config" -Method Post -Headers $admin -ContentType application/json -Body $json | Out-Null
}
function Stream-Status {
    [int](Invoke-WebRequest "$base/Videos/$RestrictedItemId/stream?static=true" -Headers $user -SkipHttpErrorCheck).StatusCode
}
if ((Stream-Status) -ne 403) { throw 'The test user must initially be denied the selected item.' }
try {
    $full = $state.config.Positions | Where-Object FullAccess | Select-Object -First 1
    if (!$full) { throw 'No full-access test position.' }
    $state.config.Assignments = @($state.config.Assignments | Where-Object { $_.UserId -ne $TestUserId })
    $state.config.Assignments += @{ UserId = $TestUserId; PositionId = $full.Id }
    Save-Config ($state.config | ConvertTo-Json -Depth 50)
    if ((Stream-Status) -notin @(200,206)) { throw 'Grant did not allow the stream.' }
    Save-Config $original
    if ((Stream-Status) -ne 403) { throw 'Revocation did not block the next request.' }
    Write-Host 'Grant and revocation checks passed.'
} finally {
    Save-Config $original
}
