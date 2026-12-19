# Client compatibility

## What “compatible” means

IRON LOCK is installed on the **server**, not on each player. Its current release (0.2.0.2) targets Jellyfin Server 12.4.0.0 and .NET 10. Jellyfin Server 10.x cannot load this build. A client app version such as Android TV 0.19.4 is a separate version number.

The server-side playback guard does not require an IRON LOCK client app. It checks selected Jellyfin HTTP playback routes before media is returned; it does not guarantee every route or workflow is covered. Whether the app presents the configured denial text is a separate feature: a live message requires a connected Jellyfin session that advertises `DisplayMessage` and a functioning WebSocket. The app still controls its own playback-error screen. IRON LOCK cannot force an unmodified client to replace that screen.

There is no universal oldest-to-newest compatibility range across Jellyfin clients. Apps are released independently, old releases differ, and the official client catalog is not a complete list of every third-party app. The table records the evidence we have; **“not tested” is not a compatibility promise**. See the [official client catalog](https://jellyfin.org/downloads/clients/all/) for the current app list.

## Official client families

| Client family | Example version evidence | Playback guard | Live custom message | Notes |
| --- | --- | --- | --- | --- |
| Jellyfin Web in a supported browser | Web client bundled with each server release; current two browser releases are Jellyfin's documented target | Server routes are guarded where listed in the security docs | Web clients are reported to support `DisplayMessage`; IRON LOCK has not been device-tested | Browser may still show its own playback error. |
| Jellyfin for Android (phone/tablet) | Versions vary independently from the server | Guarded HTTP routes only | Expected to follow the web client; not device-tested with IRON LOCK | Official app uses the Jellyfin web client as its interface. |
| Jellyfin for Android TV / Google TV / Fire TV | Android TV 0.19.4 reported on Fire TV Stick 4K (2023); 0.16.6 was named in a historical login/session issue | Guarded HTTP routes only | Conditional: the app advertises `DisplayMessage`, but a reported Fire TV setup did not receive the toast when its session/WebSocket remote-control path was unavailable | Check that the app is signed in and the WebSocket works, especially through a reverse proxy. [Fire TV report #5257](https://github.com/jellyfin/jellyfin-androidtv/issues/5257), [historical issue #3428](https://github.com/jellyfin/jellyfin-androidtv/issues/3428). |
| Jellyfin for iOS/iPadOS | Versions vary independently | Guarded HTTP routes only | Browser/iOS message delivery was reported, but IRON LOCK has not been tested on iOS | Swiftfin is a separate client. |
| Swiftfin (iOS/tvOS) | Support landed in work tracked for milestone 1.6 | Guarded HTTP routes only | Version-dependent; older releases may not support the server-pushed command | Not tested with IRON LOCK. [Issue #408](https://github.com/jellyfin/Swiftfin/issues/408). |
| Jellyfin for webOS | App wraps Jellyfin Web | Guarded HTTP routes only | Expected to follow web-client behavior; not tested with IRON LOCK on a TV | WebSocket availability and app version still matter. |
| Jellyfin for Tizen (Samsung TV) | Version-dependent | Guarded HTTP routes only | Unknown; not tested | No verified per-version message matrix. |
| Jellyfin for Roku | Version-dependent | Guarded HTTP routes only | Do not rely on live messages; server-sent `DisplayMessage` support was requested for the official Roku app | [Feature request #1111](https://github.com/jellyfin/jellyfin-roku/issues/1111). |
| Jellyfin for Xbox | Version-dependent | Guarded HTTP routes only | Unknown; not tested | No verified per-version message matrix. |
| Jellyfin Media Player 1.x | A 2026 report says message delivery works | Guarded HTTP routes only | Reported working | Not tested with IRON LOCK. |
| Jellyfin Desktop 2.0.0 | Desktop 2.0.0 report | Guarded HTTP routes only | Do not rely on it for this version: its session reported remote control disabled, preventing message delivery | [Issue #1260](https://github.com/jellyfin/jellyfin-desktop/issues/1260). |
| Jellyfin for Kodi | Version-dependent | Guarded HTTP routes only | Unknown; not tested with IRON LOCK | Check the active session capability before relying on messages. |
| JellyCon | Version-dependent | Guarded HTTP routes only | Client code advertises `DisplayMessage`; actual IRON LOCK display not tested | Message rendering remains client-specific. |
| Jellyfin MPV Shim | Version-dependent | Guarded HTTP routes only | Unknown; not tested | No verified per-version message matrix. |
| Jellyfin Vue (beta) | Version-dependent | Guarded HTTP routes only | Unknown; not tested | Experimental client; not certified here. |
| Mopidy-Jellyfin | Version-dependent | Audio route coverage is not verified for all client workflows | Not expected to provide a visual message; untested | Do not treat the current plugin as audio/DLNA access control. |

## Common third-party clients

The official client catalog also lists many independent players, including Finamp, Findroid, Fladder, Streamyfin, Infuse, and others. Their capabilities change by app and release. IRON LOCK has not tested every third-party player or historical version. The same rule applies: an app may receive a live message only if its session advertises `DisplayMessage` and its WebSocket is connected. The HTTP 403 JSON still contains the configured text, but the app can ignore it.

## Check a particular app/version

1. Sign in to the app and leave it connected to the server.
2. As an administrator, inspect `GET /Sessions` in the server API or a Jellyfin API client.
3. Find that app's session and check whether `SupportedCommands` contains `DisplayMessage`.
4. Test one denied item on that app. A supported command is necessary, but a working WebSocket and client-side message renderer are also required.

For playback testing, use a disposable library and a non-administrator test account. Confirm that denied playback is blocked, permitted playback succeeds, and unrestricted libraries still work. Record the server version, client name/version, `SupportedCommands`, and what the screen displays. Review [security coverage](SECURITY.md); this plugin has not been verified as a complete access-control boundary for every route or client.
