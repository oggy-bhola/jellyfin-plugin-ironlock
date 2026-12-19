# Testing

## Local tests

```powershell
dotnet test IronLock.sln -c Release
```

The unit suite checks playback decisions, invalid configuration, assignments, administrator access, XML serialization and route classification.

## Isolated HTTP checks

Create a disposable Jellyfin 12.4 instance with synthetic media. Create a test administrator and a non-admin user. Give both native access to two libraries. In IRON LOCK, restrict one library, grant the administrator's position playback, and leave the other user's position denied.

Run `tests/integration/PlaybackChecks.ps1` with the server URI, one restricted item ID, one open item ID and the two test user tokens. Supply tokens through variables in a private local session. Never commit them or paste them into chat.

```powershell
./tests/integration/PlaybackChecks.ps1 -Server $testServer -RestrictedItemId $restrictedId -OpenItemId $openId -AllowedToken $allowedToken -DeniedToken $deniedToken
```

The script checks metadata, selected direct streams, download, file, HLS, legacy routes, source overrides, client-name spoofing, query authentication and administrator access. HTTP 404 for the legacy alias means the route is absent on the tested server. Query authentication may be rejected by Jellyfin before the plugin.

Run the Jellyfin source route check against the exact Jellyfin checkout used for the target ABI.

```powershell
./tests/integration/RouteInventory.ps1 -JellyfinSource C:/src/jellyfin
```

## Recorded results

On isolated Windows Jellyfin 12.4, selected tests passed for visible metadata, authorized and denied direct streams, downloads, PlaybackInfo, HLS requests, alternate-source parameters, legacy HLS and administrator access. An authorized transcoded HLS segment returned 200 and the denied account received 403. The permission grant/revocation check passed, and Windows restart testing preserved the tested settings.

Linux testing on Ubuntu under WSL2 confirmed plugin loading, visible metadata, denied PlaybackInfo, direct streams and download, administrator access, dashboard authorization, allowed unrestricted playback, allowed position playback, immediate revocation, and settings and restrictions surviving restart. Linux HLS and transcoding remain untested. See [Linux testing](LINUX_TESTING.md).

The Windows unit suite has 19 tests. The integration runs cover selected HTTP paths only, not every route. These tests do not prove complete route coverage. Actual player apps, audio, varied transcodes, multi-library and linked items, SyncPlay, live media, DLNA and configuration recovery remain untested. See [client compatibility](CLIENT_COMPATIBILITY.md).




