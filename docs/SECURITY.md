# Security coverage

**Preview status.** Do not use IRON LOCK as the only access control for sensitive media. Filesystem shares, third-party plugins, independent servers and clients that already downloaded media remain outside this plugin's control.

| Route or operation | Jellyfin 12.4 control | Test status |
| --- | --- | --- |
| Video direct stream | MVC authorization filter with media-source validation | Windows and Linux selected requests tested. Alternate-source and legacy parameter checks tested on Windows. |
| PlaybackInfo GET | MVC authorization filter | Windows and Linux tested. POST is untested. |
| Video HLS master and segments | MVC authorization filter | Windows authorized and denied HLS playlist and segment tested. Linux HLS is untested. |
| File and download | MVC authorization filter | Windows authorized and denied requests tested. Linux denied download tested. |
| Legacy HLS | MVC authorization filter and startup path block | Selected route tested on Windows. Startup path block is not independently tested. |
| Audio stream | Audio and UniversalAudio controllers | Guard actions are classified. Audio playback is untested. |
| Subtitles, attachments and trickplay | Subtitle, VideoAttachments and Trickplay controllers | Guard actions are classified. Requests are untested. |
| Live streams and recordings | MediaInfo and LiveTv controllers | Requests without a resolvable item are denied. Live tests are untested. |
| Remote commands | Session controller | Remote play item IDs and resume targets are checked. Other navigation, casting and volume commands are allowed. Remote client commands are untested. |
| SyncPlay queues | SyncPlay controller | New queue items are checked. SyncPlay requests are untested. |
| SyncPlay playlist selection | SyncPlay controller | Opaque playlist item IDs cannot be resolved and are denied. Request is untested. |
| Playback reporting | Session events | Permission changes request session stops. Real client behavior is untested and the stop is best effort. |
| Browse visibility and metadata | Jellyfin native user policies | IRON LOCK does not hide libraries or metadata by position. |
| API keys | Playback guard | Denied because a key cannot be reliably mapped to a Jellyfin user position. No bypass setting is provided. |
| DLNA and UPnP | Separate service or plugin | Not covered. Check Jellyfin settings and disable when using IRON LOCK restrictions. Detection is unavailable. |
| Other plugins and direct file access | Outside this plugin | Unprotected. |

Jellyfin administrators receive Super Admin playback access by default. This setting can be changed in the IRON LOCK dashboard. Jellyfin's elevation policy still protects the dashboard API.

The route inventory compares controller routes against the Jellyfin 12.4 source baseline and checks for unclassified media-serving controllers. It is a review aid. Dynamic plugin endpoints and every non-MVC handler are outside its detection. Review the new source before accepting a changed baseline or upgrading Jellyfin.

A response already in progress may continue delivering data. A user may retain media already received. New guarded requests are checked against current permissions. Item ancestry and normalized media paths are used for library resolution. Linked media, alternate versions, symbolic links, remote paths and overlapping libraries need broader testing.

## Recovery

Back up the Jellyfin configuration and plugin data before changing access settings. If the restriction marker exists while the configuration is invalid or empty, guarded requests fail closed. Restore a known backup, inspect configuration in the administrator dashboard, then save valid settings. Disabling or uninstalling the plugin removes its protection.

## Reporting

Report suspected vulnerabilities privately through the repository security advisories. Do not include tokens, private server addresses or real media paths.


