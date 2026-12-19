# Client compatibility

Raw HTTP was tested against Jellyfin Server 12.4 on Windows and Ubuntu under WSL2. No actual player app or device has been tested with IRON LOCK. Guarded denials return HTTP 403 with JSON that includes the configured text. IRON LOCK also sends Jellyfin's `DisplayMessage` command to the user's connected sessions when they advertise that command. The server cannot force an app to show its own playback error text.

**Client version and server version are separate.** IRON LOCK 0.2.0.1 is built for Jellyfin Server 12.4.0.0 and .NET 10. It is not a Jellyfin 10.x plugin build. Client apps may be newer or older independently; for a live message to appear, the app must keep its Jellyfin WebSocket connected and report `DisplayMessage` in its session capabilities.

| Client | Playback blocked | Message | Tested version | Method |
| --- | --- | --- | --- | --- |
| Raw HTTP | Selected video and download routes denied, authorized and unrestricted streams allowed | HTTP 403 JSON contains configured text; single-line response header also provided | Jellyfin Server 12.4.0.0 on Windows and Ubuntu WSL2 | Automated integration checks |
| Jellyfin Web in a browser | Server message command is supported by the web client; IRON LOCK behavior not device-tested | Expected to display a live message when its WebSocket is connected; playback error text remains client-controlled | Not tested with IRON LOCK | Web client behavior inferred from its advertised capability |
| Jellyfin for webOS | App wraps Jellyfin Web; IRON LOCK behavior not device-tested | Expected to follow web client behavior while connected | Not tested with IRON LOCK | [App is a web client wrapper](https://github.com/jellyfin/jellyfin-webos/blob/master/README.md) |
| Jellyfin for Android phone/tablet | App wraps Jellyfin Web; IRON LOCK behavior not device-tested | Expected to follow web client behavior while connected | Not tested with IRON LOCK | [App description](https://github.com/jellyfin/jellyfin-android) |
| Jellyfin Android TV 0.19.4 on Fire TV Stick | Client advertises DisplayMessage; a Fire TV report found delivery failed when session remote control/WebSocket was unavailable | Conditional; verify server/client WebSocket connectivity | Android TV 0.19.4 report on Fire TV Stick 4K (not tested with IRON LOCK) | [Client issue #5257](https://github.com/jellyfin/jellyfin-androidtv/issues/5257) |
| Roku | No server-sent DisplayMessage support reported | Do not expect the live message; the app may show its own playback error | Not tested with IRON LOCK | [Roku issue #1111](https://github.com/jellyfin/jellyfin-roku/issues/1111) |
| Jellyfin Desktop 2.0.0 | A reported session capability issue prevents server messages | Do not rely on live messages for this version | Desktop 2.0.0 report | [Desktop issue #1260](https://github.com/jellyfin/jellyfin-desktop/issues/1260) |
| Swiftfin | DisplayMessage support added in work tracked for Swiftfin 1.6; older versions may lack it | Version-dependent; not tested with IRON LOCK | Not tested with IRON LOCK | [Swiftfin issue #408](https://github.com/jellyfin/Swiftfin/issues/408) |
| iOS/iPadOS, Samsung TV, Kodi, Infuse, Jellyfin Media Player, other clients | Not tested with IRON LOCK | Depends on each app's advertised command support and live connection | — | Unverified |
| DLNA and UPnP | Outside plugin protection | No IRON LOCK message guarantee | — | Outside verified coverage |

On each device, sign in as a test user. Check that metadata is visible, restricted playback is denied, and an allowed item plays. Record both the app version and its Jellyfin session `SupportedCommands`; `DisplayMessage` must be present, and its WebSocket must remain connected, for the live notification path. The HTTP response still contains the configured text, but app playback screens may hide it. Test seeking and transcoding as well.

## Manual device checklist

Use a disposable library and non administrator test account. Confirm Jellyfin already grants the account native access to that library, sign in, open an item, and attempt playback. Verify the denied response or message. Then grant playback to the test position and confirm playback starts. Also test an unrestricted item, seeking, direct play, transcoding and casting where available. Restore the test library and permissions when done.

1. Jellyfin Web in a desktop browser
2. Jellyfin Android phone app
3. Jellyfin Android TV app
4. Jellyfin iPhone app
5. Kodi with JellyCon or Jellyfin for Kodi
