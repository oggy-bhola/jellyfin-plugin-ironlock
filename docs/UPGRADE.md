# Upgrade and rollback

Back up Jellyfin data, the IRON LOCK configuration and the plugin data folder before changing versions. Keep a copy of the current plugin package.

Review the target ABI and security coverage for every Jellyfin upgrade. Run the route-inventory check against that exact Jellyfin source and review its differences. Install and test the new version on a disposable instance first. Recheck denied and authorized playback after restarting.

For rollback, stop Jellyfin, restore the backed-up plugin files and configuration, then start Jellyfin. Verify the log and test access again. Removing the plugin removes its playback restrictions.
