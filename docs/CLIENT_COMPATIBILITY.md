# Client compatibility

Raw HTTP was tested against Jellyfin 12.4 on Windows and Ubuntu under WSL2. No actual player app or device was tested. Guarded denials return HTTP 403 with JSON that includes the configured text. Jellyfin’s client behavior and the displayed message are unknown until tested on that app.

| Client | Playback blocked | Message | Tested version | Method |
| --- | --- | --- | --- | --- |
| Raw HTTP | Selected video and download routes denied, authorized and unrestricted streams allowed | JSON response | Jellyfin 12.4.0.0 on Windows and Ubuntu WSL2 | Automated integration checks |
| Web desktop and mobile | Untested | Untested | — | — |
| Android phone and tablet | Untested | Untested | — | — |
| Android TV, Google TV, Fire TV | Untested | Untested | — | — |
| iOS and iPadOS | Untested | Untested | — | — |
| Swiftfin and Infuse | Untested | Untested | — | — |
| Jellyfin Desktop and Media Player | Untested | Untested | — | — |
| Roku, Samsung and LG TV | Untested | Untested | — | — |
| Kodi with JellyCon or Jellyfin for Kodi | Untested | Untested | — | — |
| Finamp, Gelli, Streamyfin | Untested | Untested | — | — |
| DLNA and UPnP | Unprotected | Untested | — | Outside verified coverage |

On each device, sign in as a test user. Check that metadata is visible, restricted playback is denied, and an allowed item plays. Repeat with a permitted position and record the app version and displayed message. Test seeking and transcoding as well.

## Manual device checklist

Use a disposable library and non administrator test account. Confirm Jellyfin already grants the account native access to that library, sign in, open an item, and attempt playback. Verify the denied response or message. Then grant playback to the test position and confirm playback starts. Also test an unrestricted item, seeking, direct play, transcoding and casting where available. Restore the test library and permissions when done.

1. Jellyfin Web in a desktop browser
2. Jellyfin Android phone app
3. Jellyfin Android TV app
4. Jellyfin iPhone app
5. Kodi with JellyCon or Jellyfin for Kodi
