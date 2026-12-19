using Jellyfin.Plugin.IronLock.Audit;
using Jellyfin.Plugin.IronLock.Configuration;
using Jellyfin.Plugin.IronLock.Security;
using Jellyfin.Plugin.IronLock.Services;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text;

namespace Jellyfin.Plugin.IronLock.Api;

[ApiController]
[Route("IronLock")]
[Authorize(Policy = "RequiresElevation")]
public sealed class IronLockController(IronLockStore store, IUserManager users, ILibraryManager libraries, ItemResolver resolver, AuditService audit, SessionGuard sessions) : ControllerBase
{
    private Guid Actor => Guid.TryParse(User.FindFirst("Jellyfin-UserId")?.Value, out var id) ? id : Guid.Empty;

    [HttpGet("State")]
    public IActionResult State() => Ok(new
    {
        config = store.Read(),
        users = users.GetUsers().Select(u => new { id = u.Id, name = u.Username, lastSeen = u.LastActivityDate }).ToArray(),
        libraries = libraries.GetVirtualFolders().Select(l => new { id = l.ItemId, name = l.Name }).ToArray()
    });

    [HttpPost("Config")]
    public async Task<IActionResult> Save([FromBody] PluginConfiguration config)
    {
        try
        {
            IronLockStore.ValidateForSave(config);
            var knownLibraries = libraries.GetVirtualFolders().Select(l => Guid.TryParse(l.ItemId, out var id) ? id : Guid.Empty).ToHashSet();
            var knownUsers = users.GetUsers().Select(u => u.Id).ToHashSet();
            if (config.RestrictedLibraries.Any(l => !knownLibraries.Contains(l.LibraryId)) ||
                config.Assignments.Any(a => !knownUsers.Contains(a.UserId)) ||
                config.Positions.Any(p => p.Permissions.Any(x => !knownLibraries.Contains(x.LibraryId))))
                return BadRequest(new { error = "Configuration references a missing user or library." });
            var current = store.Read();
            foreach (var assignment in config.Assignments)
            {
                var previousAssignment = current.Assignments.FirstOrDefault(a => a.UserId == assignment.UserId);
                assignment.LastKnownUserName = users.GetUserById(assignment.UserId)?.Username ?? "";
                if (previousAssignment?.PositionId != assignment.PositionId)
                {
                    assignment.AssignedBy = Actor;
                    assignment.AssignedAtUtc = DateTime.UtcNow;
                }
                else
                {
                    assignment.AssignedBy = previousAssignment.AssignedBy;
                    assignment.AssignedAtUtc = previousAssignment.AssignedAtUtc;
                }
            }
            var previous = store.Save(config);
            var actorName = Actor == Guid.Empty ? "API key" : users.GetUserById(Actor)?.Username ?? "";
            WriteChanges(previous, config, actorName);
            if (config.KickActiveSessionsOnRevoke) await sessions.RecheckAsync();
            return Ok(new { saved = true });
        }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    private void WriteChanges(PluginConfiguration before, PluginConfiguration after, string actorName)
    {
        void Log(string type, Guid user = default, Guid item = default, string name = "") =>
            audit.Write(type, user, item, "Configuration updated", Actor, actorName, name);
        foreach (var a in after.Assignments)
        {
            var old = before.Assignments.FirstOrDefault(x => x.UserId == a.UserId);
            if (old?.PositionId != a.PositionId) Log("UserAssigned", a.UserId, name: users.GetUserById(a.UserId)?.Username ?? "");
        }
        foreach (var a in before.Assignments.Where(x => !after.Assignments.Any(y => y.UserId == x.UserId)))
            Log("UserUnassigned", a.UserId, name: users.GetUserById(a.UserId)?.Username ?? "");
        foreach (var p in after.Positions)
        {
            var old = before.Positions.FirstOrDefault(x => x.Id == p.Id);
            if (old is null) Log("PositionCreated", item: p.Id);
            else if (JsonSerializer.Serialize(old.Permissions) != JsonSerializer.Serialize(p.Permissions) || old.FullAccess != p.FullAccess)
                Log("PositionPermissionsChanged", item: p.Id);
            else if (old.Name != p.Name || old.Rank != p.Rank) Log("PositionEdited", item: p.Id);
        }
        foreach (var p in before.Positions.Where(x => !after.Positions.Any(y => y.Id == x.Id))) Log("PositionDeleted", item: p.Id);
        foreach (var l in after.RestrictedLibraries.Where(x => !before.RestrictedLibraries.Any(y => y.LibraryId == x.LibraryId)))
            Log("LibraryRestricted", item: l.LibraryId);
        foreach (var l in before.RestrictedLibraries.Where(x => !after.RestrictedLibraries.Any(y => y.LibraryId == x.LibraryId)))
            Log("LibraryUnrestricted", item: l.LibraryId);
        if (before.AccessDeniedMessage != after.AccessDeniedMessage) Log("MessageChanged");
        Log("SettingsChanged");
    }

    [HttpPost("Validate")]
    public IActionResult Validate([FromBody] PluginConfiguration config)
    {
        try
        {
            IronLockStore.ValidateForSave(config);
            return Ok(new { valid = true, positions = config.Positions.Length, assignments = config.Assignments.Length, libraries = config.RestrictedLibraries.Length });
        }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpGet("Audit")]
    public IActionResult Audit([FromQuery] int offset = 0, [FromQuery] int limit = 100,
        [FromQuery] string? type = null, [FromQuery] Guid? userId = null,
        [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
    {
        var entries = FilterAudit(type, userId, from, to).ToArray();
        return Ok(new { total = entries.Length, entries = entries.Skip(Math.Max(0, offset)).Take(Math.Clamp(limit, 1, 500)).ToArray() });
    }

    [HttpGet("Audit/Csv")]
    public IActionResult AuditCsv([FromQuery] string? type = null, [FromQuery] Guid? userId = null,
        [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null)
    {
        static string Cell(string value)
        {
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var csv = new StringBuilder("TimestampUtc,EventType,UserId,UserName,ItemId,ActorId,ActorName,Detail\n");
        foreach (var e in FilterAudit(type, userId, from, to))
            csv.AppendLine(string.Join(",", new[] { e.TimestampUtc.ToString("O"), e.EventType, e.UserId.ToString(),
                e.UserName ?? "", e.ItemId.ToString(), e.ActorId.ToString(), e.ActorName ?? "", e.Detail }.Select(Cell)));
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "ironlock-audit.csv");
    }

    private IEnumerable<AuditEntry> FilterAudit(string? type, Guid? userId, DateTime? from, DateTime? to) =>
        audit.Read().Where(e => (string.IsNullOrEmpty(type) || e.EventType.Equals(type, StringComparison.OrdinalIgnoreCase))
            && (!userId.HasValue || e.UserId == userId.Value)
            && (!from.HasValue || e.TimestampUtc >= from.Value.ToUniversalTime())
            && (!to.HasValue || e.TimestampUtc <= to.Value.ToUniversalTime()));

    [HttpGet("Test")]
    public IActionResult Test([FromQuery] Guid userId, [FromQuery] Guid itemId, [FromQuery] string action = "Play")
    {
        if (users.GetUserById(userId) is null) return BadRequest(new { error = "User not found" });
        if (action is not ("Play" or "Download")) return BadRequest(new { error = "Permission tests support playback or download only." });
        var decision = resolver.Check(store.Read(), userId, itemId, action);
        return Ok(decision);
    }
}
