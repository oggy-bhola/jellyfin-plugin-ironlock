# Linux integration results

Jellyfin Server 12.4.0.0 on Ubuntu under WSL2 loaded an IRON LOCK 0.1.0.0 test package. The test generated synthetic media and used test accounts in a separate data directory. It did not modify the existing Jellyfin service. This is historical integration evidence for the authorization paths; it is not a device test and does not certify every route or client in release 0.2.0.2.

All listed checks passed. They covered plugin startup, visible item metadata, denied PlaybackInfo, denied direct stream and download, administrator plugin API access, non-administrator dashboard denial, unrestricted playback, position-based playback grants, immediate revocation, and settings and restrictions after restart.

Linux HLS, transcoding, SyncPlay, audio and real client apps were not tested. The Windows server integration separately passed 18 selected playback HTTP checks and the grant/revocation check. The Windows build passed 19 unit tests with zero build warnings.
