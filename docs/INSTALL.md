# Installation

This is preview version 0.2.0.2 for Jellyfin Server 12.4.0.0 and .NET 10. Jellyfin Server 10.x is not supported by this build. Do not use it as the only protection for sensitive media. Read [security coverage](SECURITY.md) first.

## Build a package

Install .NET 10 and PowerShell 7. Run the following from the repository root

```powershell
./scripts/Build-Package.ps1
```

The ZIP and MD5 checksum appear in `artifacts`. For a release build, the package script can also generate a repository manifest using the `-Repository owner/repo` argument. The manifest URL only becomes usable after the matching release assets are published.

## Manual test installation on Debian or Ubuntu

Back up Jellyfin data first. Copy the ZIP and `scripts/install-local.sh` to the test server. Confirm that the plugin directory matches the installation's actual data path. The script refuses to overwrite an existing target directory.

```bash
sudo bash install-local.sh /path/to/iron-lock_0.2.0.2.zip
```

The script stops and starts Jellyfin and installs the DLL and metadata under `/var/lib/jellyfin/plugins/IronLock_0.2.0.2/`. Check the server log for load errors.

## Repository installation

Add `https://raw.githubusercontent.com/oggy-bhola/jellyfin-plugin-ironlock/main/manifest.json` under Dashboard → Plugins → Repositories. Save the repository, install IRON LOCK from the catalog, then restart Jellyfin. This preview targets Jellyfin 12.4.0.0 only.

## Test configuration

Open Dashboard → Plugins → IRON LOCK. Leave Jellyfin administrators on the default Super Admin access behavior. Select a disposable library, assign a position to a test user, and grant playback only to the permitted position. Jellyfin native user policies still manage library browsing. Save and run the checks in [testing](TESTING.md).

## If a user can still play

Check the exact library containing the item in **Restricted libraries**. Unchecked libraries are not restricted, and if no libraries are checked IRON LOCK does not block playback. Then check the user's saved position assignment, whether that position has **Play all restricted libraries** enabled, and whether the account is a Jellyfin administrator (administrator Super Admin access is enabled by default). Use **Permission tester** with the affected user and item. If it says Deny but that same user can still play the item, record the server version, client name/version, and item/library IDs; enable allowed-playback audit logging and inspect the log for the request. That points to a route or delivery path needing investigation.



