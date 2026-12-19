# Architecture

IRON LOCK is a Jellyfin 12.4 plugin built for .NET 10. It stores positions, user assignments and library playback permissions in the plugin configuration. The administrator API validates edits and records audit events. Playback decisions are made by an MVC authorization filter before selected media actions run.

The guard resolves media through Jellyfin item ancestry, collection folders and normalized library paths. When a request supplies a media-source ID or legacy source parameter, IRON LOCK checks that source too. If a source cannot be resolved, the request fails closed. The route-inventory script checks declarations against the pinned Jellyfin 12.4 baseline and flags new media-serving controllers that are not classified.

Remote commands that start playback are checked against their item IDs. Ordinary remote-control commands pass through. SyncPlay requests that add identifiable item IDs to a queue are checked. Operations using opaque playlist identifiers are denied because the filter cannot map those identifiers back to media safely. Live stream routes without a request-resolvable item are denied while restrictions are active.

Jellyfin's native user policies continue to control library and metadata browsing. The dashboard exposes no position-based browse-visibility controls because responses cannot be filtered comprehensively by this plugin.

Jellyfin API keys do not identify a user position reliably, so guarded playback requests authenticated only with API keys are denied. Jellyfin administrators receive Super Admin playback access by default. Dashboard administration remains governed by Jellyfin elevation requirements.

The route-inventory script compares route declarations with a Jellyfin 12.4 source baseline and looks for known media-serving response APIs in unclassified controllers. New plugin endpoints, direct file access and non-MVC delivery can still fall outside this guard. DLNA and UPnP are not protected.
