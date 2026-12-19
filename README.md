# IRON LOCK

IRON LOCK assigns Jellyfin users to positions and limits playback in selected libraries. Jellyfin's native user policies continue to control which libraries and metadata users can browse.

**Preview release: 0.2.0.2.** The plugin targets Jellyfin Server 12.4.0.0 and .NET 10; Jellyfin Server 10.x is not supported by this build. Client app versions are separate. Apps that advertise `DisplayMessage` and maintain their WebSocket connection may show the configured message as a live notification; apps that lack the command may show only their generic playback error. See the [client compatibility notes](docs/CLIENT_COMPATIBILITY.md). Do not use this plugin as the only protection for sensitive media. Third party plugins, DLNA, clients with saved media, filesystem access, and routes outside the tested guard remain outside its protection.

## Included features

- Position assignments and per library playback permissions
- Super Admin playback access for Jellyfin administrators by default, with a setting to change this
- An administrator dashboard with user and position management, denied access messages, audit search, CSV export, configuration validation, and a permission tester
- Pushes configured denial messages to connected Jellyfin clients that advertise DisplayMessage support; the text is also included in the HTTP 403 response body and a single-line `X-IronLock-Message` header
- Request time playback checks for selected Jellyfin 12.4 routes, plus best effort stop requests after permission changes

Position based library or metadata hiding is unavailable. Continue to manage browsing access with Jellyfin's native user policies. API keys are denied for guarded playback because IRON LOCK cannot reliably associate them with a Jellyfin user. DLNA is outside the verified protection path.

## Install from the plugin catalog

Add `https://raw.githubusercontent.com/oggy-bhola/jellyfin-plugin-ironlock/main/manifest.json` under Dashboard → Plugins → Repositories. Save it, install IRON LOCK from the catalog, and restart Jellyfin. This preview targets Jellyfin 12.4.0.0. Read [security coverage](docs/SECURITY.md) before applying restrictions.

## Build and test

Install .NET 10 SDK and PowerShell 7. From the repository root run

```powershell
dotnet build IronLock.sln -c Release
dotnet test IronLock.sln -c Release
./scripts/Build-Package.ps1
```

The package is written to `artifacts/iron-lock_0.2.0.2.zip`. See [installation](docs/INSTALL.md), [security coverage](docs/SECURITY.md), [testing](docs/TESTING.md), [Linux test results](docs/LINUX_TESTING.md), and [client compatibility](docs/CLIENT_COMPATIBILITY.md).

## License

GPL-3.0-only. See [LICENSE](LICENSE).
