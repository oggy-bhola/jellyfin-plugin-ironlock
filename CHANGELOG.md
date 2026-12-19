# Changelog

## Unreleased

- Expanded the client compatibility matrix with version-specific evidence and testing guidance. No client can be forced to show custom text by a server plugin if it lacks message support or replaces playback errors with its own UI.

## 0.2.0.3 preview

- Show the Jellyfin server's validation reason when saving settings fails, instead of a generic HTTP 400 message.

## 0.2.0.2 preview

- Warn when no libraries are restricted, since position assignments alone do not block playback.
- Explain full-playback positions and Jellyfin administrator bypass behavior in the settings page.
- Add troubleshooting steps for users who can still play an item.

## 0.2.0.1 preview

- Keep the HTTP denial header valid when the configured message contains line breaks; the JSON response and live client message retain the full text.

## 0.2.0.0 preview

- Simplified the admin page by collapsing diagnostics, audit, import/export, and coverage details.
- Push the configured denial text to connected Jellyfin clients that advertise the DisplayMessage command, with per-user throttling.
- Include the denial text in the `X-IronLock-Message` response header as well as the JSON 403 body.
- Client support varies; unsupported apps may continue to show their own generic playback error.

## 0.1.0.0 preview

- Added position assignments, restricted-library playback rules, an administrator dashboard and audit export.
- Added Super Admin playback access for Jellyfin administrators by default.
- Checked remote play and resume target items. Added checks for new SyncPlay queue items and blocked opaque playlist selection while restrictions are enabled.
- Removed unimplemented position-based library and metadata visibility controls. Jellyfin native user policies manage browsing.
- Added Windows and WSL Linux Jellyfin 12.4 integration coverage and source route review tooling.
- Preview release only. Client, complete route, DLNA, audio, SyncPlay and Linux restart coverage remain incomplete.
