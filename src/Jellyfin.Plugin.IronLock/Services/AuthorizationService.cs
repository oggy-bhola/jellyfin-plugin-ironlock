using Jellyfin.Plugin.IronLock.Configuration;

namespace Jellyfin.Plugin.IronLock.Services;

public record Decision(bool Allowed, string Reason);

public static class AuthorizationService
{
    public static Decision Decide(PluginConfiguration config, Guid userId, IEnumerable<Guid> libraryIds, string action, bool isAdministrator = false)
    {
        try
        {
            if (action is not ("Play" or "Stream" or "Transcode" or "Download"))
                return new(false, "Unknown action");
            IronLockStore.Validate(config);
            if (userId == Guid.Empty) return new(false, "Authenticated user required");
            if (isAdministrator && config.AdministratorsAreSuperAdmin) return new(true, "Jellyfin administrator has Super Admin access");
            var assignment = config.Assignments.FirstOrDefault(a => a.UserId == userId);
            var positionId = assignment?.PositionId ?? config.DefaultPositionId;
            var position = config.Positions.SingleOrDefault(p => p.Id == positionId);
            if (position is null) return new(false, "Position missing");
            if (position.FullAccess) return new(true, "Full-access position");
            var restricted = config.RestrictedLibraries.Select(l => l.LibraryId).ToHashSet();
            foreach (var id in libraryIds.Distinct().Where(restricted.Contains))
            {
                var permission = position.Permissions.FirstOrDefault(p => p.LibraryId == id);
                bool allowed = permission?.CanPlay ?? false;
                if (!allowed) return new(false, "Position lacks permission for a restricted library");
            }
            return new(true, "No denied restricted library");
        }
        catch
        {
            return new(false, "Invalid authorization configuration");
        }
    }
}
