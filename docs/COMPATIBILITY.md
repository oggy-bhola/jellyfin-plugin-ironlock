# Compatibility

The target is Jellyfin Server 12.4, .NET 10 and Jellyfin.Controller/Jellyfin.Model 12.4.0. The repository's current target ABI is 12.4.0.0 (IRON LOCK 0.2.0.2). Jellyfin Server 10.x is not supported by this build; app versions such as Android TV 0.19.x are separate from the server version.

The official release source is [v12.4](https://github.com/jellyfin/jellyfin/tree/83d0d0e7f76e23e2e085c8ff67d28b772d35967d). Relevant files include

- [Plugin service registration](https://github.com/jellyfin/jellyfin/blob/v12.4/MediaBrowser.Controller/Plugins/IPluginServiceRegistrator.cs)
- [Server startup pipeline](https://github.com/jellyfin/jellyfin/blob/v12.4/Jellyfin.Server/Startup.cs)
- [Authentication claims](https://github.com/jellyfin/jellyfin/blob/v12.4/Jellyfin.Api/Auth/CustomAuthenticationHandler.cs)
- [Video routes](https://github.com/jellyfin/jellyfin/blob/v12.4/Jellyfin.Api/Controllers/VideosController.cs)
- [Streaming request handling](https://github.com/jellyfin/jellyfin/blob/v12.4/Jellyfin.Api/Helpers/StreamingHelpers.cs)
- [Legacy HLS routes](https://github.com/jellyfin/jellyfin/blob/v12.4/Jellyfin.Api/Controllers/HlsSegmentController.cs)

The [official template](https://github.com/jellyfin/jellyfin-plugin-template) supplies the plugin and configuration page conventions. Packaging fields follow [JPRM](https://github.com/oddstr13/jellyfin-plugin-repository-manager) and the [Jellyfin package models](https://github.com/jellyfin/jellyfin/tree/v12.4/MediaBrowser.Model/Updates).

The release build and selected HTTP checks were run on the official Windows 12.4 portable server and Ubuntu 12.4 under WSL2. Real client applications and the separate KOS server remain untested. A matching target ABI does not establish compatibility with later server releases. Message delivery is a client capability: a client must advertise `DisplayMessage` and maintain a working WebSocket connection, and its own playback UI may still choose a generic error.

See the [client compatibility matrix](CLIENT_COMPATIBILITY.md) for client-family notes and the commands needed to check an individual app session.

