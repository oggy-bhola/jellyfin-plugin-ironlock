using System.Security.Claims;
using System.Text.Json;
using Jellyfin.Data;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.IronLock.Audit;
using Jellyfin.Plugin.IronLock.Services;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.MediaEncoding;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Jellyfin.Plugin.IronLock.Security;

public sealed class PlaybackGuardFilter(IronLockStore store, ItemResolver resolver, IUserManager users, AuditService audit, ITranscodeManager transcodes, ISessionManager sessions, AccessDeniedNotifier notifier) : IAsyncAuthorizationFilter
{
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action) return Task.CompletedTask;
        var controller = action.ControllerName;
        var method = action.ActionName;
        if (!IsGuarded(controller, method)) return Task.CompletedTask;
        try
        {
            var config = store.Snapshot();
            if (config.RestrictedLibraries.Length == 0) return Task.CompletedTask;
            var principal = context.HttpContext.User;
            var userClaim = principal.FindFirstValue("Jellyfin-UserId");
            if (principal.Identity?.IsAuthenticated != true || !Guid.TryParse(userClaim, out var userId) ||
                userId == Guid.Empty || users.GetUserById(userId) is null ||
                bool.TryParse(principal.FindFirstValue("Jellyfin-IsApiKey"), out var apiKey) && apiKey)
            {
                Deny(context, config.AccessDeniedMessage, Guid.Empty, Guid.Empty, "User identity required");
                return Task.CompletedTask;
            }
            var user = users.GetUserById(userId)!;
            var isAdministrator = user.HasPermission(PermissionKind.IsAdministrator);
            if (config.AdministratorsAreSuperAdmin && isAdministrator) return Task.CompletedTask;

            if (controller == "Session" && method == "Play")
            {
                var ids = context.HttpContext.Request.Query["itemIds"].SelectMany(v => (v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToArray();
                if (ids.Length == 0 || ids.Any(id => !Guid.TryParse(id, out var item) || !resolver.Check(config, userId, item, "Play").Allowed))
                    Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "Remote play target is missing or not authorized");
                return Task.CompletedTask;
            }
            if (controller == "Session" && method == "DisplayContent")
            {
                var rawId = context.HttpContext.Request.Query["itemId"].FirstOrDefault();
                if (!Guid.TryParse(rawId, out var item) || item == Guid.Empty || !resolver.Check(config, userId, item, "Play").Allowed)
                    Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "Remote display target is missing or not authorized");
                return Task.CompletedTask;
            }
            if (controller == "Session" && method == "SendPlaystateCommand")
            {
                var sessionId = context.RouteData.Values["sessionId"]?.ToString();
                var target = sessions.Sessions.FirstOrDefault(s => s.Id.Equals(sessionId, StringComparison.OrdinalIgnoreCase))?.FullNowPlayingItem?.Id;
                if (!target.HasValue || !resolver.Check(config, userId, target.Value, "Play").Allowed)
                    Deny(context, config.AccessDeniedMessage, userId, target ?? Guid.Empty, "Remote resume target is missing or not authorized");
                return Task.CompletedTask;
            }
            if (controller == "Session" && method is "SendGeneralCommand" or "SendFullGeneralCommand")
            {
                var commandName = method == "SendGeneralCommand" ? context.RouteData.Values["command"]?.ToString() : null;
                var command = method == "SendFullGeneralCommand" ? ReadCommand(context.HttpContext.Request) : null;
                var name = commandName ?? command?.Name;
                if (string.IsNullOrWhiteSpace(name))
                {
                    Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "Remote command could not be read");
                    return Task.CompletedTask;
                }
                if (name is "Play" or "PlayMediaSource" or "PlayTrailers" or "DisplayContent")
                {
                    var ids = command?.ItemIds ?? [];
                    if (ids.Length == 0 || ids.Any(item => !resolver.Check(config, userId, item, "Play").Allowed))
                        Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "Remote play target is missing or not authorized");
                }
                return Task.CompletedTask;
            }
            if (controller == "SyncPlay" && method is "SyncPlayQueue" or "SyncPlaySetNewQueue")
            {
                var ids = ReadGuidArray(context.HttpContext.Request, method == "SyncPlayQueue" ? "ItemIds" : "PlayingQueue");
                if (ids is null || ids.Length == 0 || ids.Any(item => !resolver.Check(config, userId, item, "Play").Allowed))
                    Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "SyncPlay queue contains an unresolved or unauthorized item");
                return Task.CompletedTask;
            }
            // These select an existing playlist item by an opaque playlist ID. Jellyfin 12.4
            // does not expose its item mapping to MVC filters, so selecting the target cannot be verified.
            if (controller == "SyncPlay" && method is "SyncPlaySetPlaylistItem" or "SyncPlayNextItem" or "SyncPlayPreviousItem")
            {
                Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "SyncPlay target item cannot be resolved by Jellyfin 12.4 filters");
                return Task.CompletedTask;
            }
            if (controller is "HlsSegment" or "LiveTv" || controller == "MediaInfo" && method == "OpenLiveStream")
            {
                Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "Media target cannot be resolved by the HTTP request");
                return Task.CompletedTask;
            }
            string[] keys = ["itemId", "routeItemId", "videoId"];
            Guid itemId = Guid.Empty;
            foreach (var key in keys)
            {
                if (context.RouteData.Values.TryGetValue(key, out var value) && Guid.TryParse(value?.ToString(), out itemId) && itemId != Guid.Empty) break;
            }
            if (itemId == Guid.Empty)
            {
                Deny(context, config.AccessDeniedMessage, userId, Guid.Empty, "Item identity required");
                return Task.CompletedTask;
            }
            var decision = resolver.Check(config, userId, itemId, "Play", isAdministrator && config.AdministratorsAreSuperAdmin);
            if (decision.Allowed)
            {
                var query = context.HttpContext.Request.Query;
                // Jellyfin's legacy Params field can override MediaSourceId.
                var parameters = query["params"].FirstOrDefault()?.Split(';');
                var routeSource = context.RouteData.Values["mediaSourceId"]?.ToString();
                var querySource = query["mediaSourceId"].FirstOrDefault();
                var parameterSource = parameters is { Length: > 2 } ? parameters[2] : null;
                var liveStream = query["liveStreamId"].FirstOrDefault();
                var session = query["playSessionId"].FirstOrDefault();
                var job = string.IsNullOrWhiteSpace(session) ? null : transcodes.GetTranscodingJob(session);
                if (!string.IsNullOrWhiteSpace(liveStream) ||
                    !SourceAllowed(routeSource, itemId, userId, config) ||
                    !SourceAllowed(querySource, itemId, userId, config) ||
                    !SourceAllowed(parameterSource, itemId, userId, config) ||
                    job is not null && (job.MediaSource is null ||
                        !SourceAllowed(job.MediaSource.Id, itemId, userId, config, requireId: true)))
                    decision = new(false, "Alternate source could not be authorized");
            }
            if (!decision.Allowed)
                Deny(context, config.AccessDeniedMessage, userId, itemId, decision.Reason);
            else if (config.LogAllowedPlayback)
                audit.Write("PlaybackAllowed", userId, itemId, "Authorized", userName: users.GetUserById(userId)?.Username ?? "");
        }
        catch
        {
            Deny(context, "Access denied", Guid.Empty, Guid.Empty, "Authorization error");
        }
        return Task.CompletedTask;
    }

    private static (string Name, Guid[] ItemIds)? ReadCommand(HttpRequest request)
    {
        try
        {
            using var document = ReadJson(request);
            var root = document.RootElement;
            if (!TryGetPropertyIgnoreCase(root, "Name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String) return null;
            var name = nameElement.GetString() ?? "";
            var ids = new List<Guid>();
            if (TryGetPropertyIgnoreCase(root, "Arguments", out var arguments) && arguments.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in arguments.EnumerateObject())
                {
                    if (property.Name.Contains("itemId", StringComparison.OrdinalIgnoreCase) || property.Name.Equals("ids", StringComparison.OrdinalIgnoreCase))
                    {
                        var values = property.Value.ValueKind == JsonValueKind.Array ? property.Value.EnumerateArray().Select(x => x.ToString()) : [property.Value.ToString()];
                        foreach (var value in values) if (Guid.TryParse(value, out var id) && id != Guid.Empty) ids.Add(id);
                    }
                }
            }
            return (name, ids.ToArray());
        }
        catch { return null; }
    }

    private static Guid[]? ReadGuidArray(HttpRequest request, string property)
    {
        try
        {
            using var document = ReadJson(request);
            if (!TryGetPropertyIgnoreCase(document.RootElement, property, out var array) || array.ValueKind != JsonValueKind.Array) return null;
            var result = new List<Guid>();
            foreach (var value in array.EnumerateArray())
                if (!Guid.TryParse(value.ToString(), out var id) || id == Guid.Empty) return null;
                else result.Add(id);
            return result.ToArray();
        }
        catch { return null; }
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static JsonDocument ReadJson(HttpRequest request)
    {
        request.EnableBuffering();
        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        var json = reader.ReadToEnd();
        request.Body.Position = 0;
        return JsonDocument.Parse(json);
    }

    private bool SourceAllowed(string? source, Guid itemId, Guid userId, Configuration.PluginConfiguration config, bool requireId = false)
    {
        if (string.IsNullOrWhiteSpace(source)) return !requireId;
        return Guid.TryParse(source, out var id) && id != Guid.Empty &&
            (id == itemId || resolver.Check(config, userId, id, "Play").Allowed);
    }

    public static bool IsGuarded(string controller, string action) => controller switch
    {
        "Videos" => action is "GetVideoStream" or "GetVideoStreamByContainer",
        "Audio" or "UniversalAudio" or "DynamicHls" or "HlsSegment" or "VideoAttachments" or "Trickplay" => true,
        "MediaInfo" => action is "GetPlaybackInfo" or "GetPostedPlaybackInfo" or "OpenLiveStream",
        "Library" => action is "GetFile" or "GetDownload",
        "Subtitle" => action is "GetSubtitle" or "GetSubtitleWithTicks" or "GetSubtitlePlaylist",
        "LiveTv" => action is "GetLiveRecordingFile" or "GetLiveStreamFile",
        "Session" => action is "Play" or "DisplayContent" or "SendGeneralCommand" or "SendFullGeneralCommand" or "SendPlaystateCommand",
        "SyncPlay" => action is "SyncPlayQueue" or "SyncPlaySetNewQueue" or "SyncPlaySetPlaylistItem" or "SyncPlayNextItem" or "SyncPlayPreviousItem",
        _ => false
    };

    private void Deny(AuthorizationFilterContext context, string message, Guid user, Guid item, string reason)
    {
        var name = user == Guid.Empty ? "" : users.GetUserById(user)?.Username ?? "";
        audit.Write("PlaybackDenied", user, item, reason, userName: name);
        if (user != Guid.Empty)
        {
            var headerMessage = string.Join(' ', message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            context.HttpContext.Response.Headers["X-IronLock-Message"] = headerMessage;
            _ = notifier.NotifyAsync(user, message);
        }
        context.Result = new ObjectResult(new { error = "ACCESS_DENIED", message }) { StatusCode = 403 };
    }
}

