using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.IronLock.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    public const string DefaultMessage = "ACCESS DENIED\n\nThis library is only for the Great Chool.\n\nYou are not authorized to access this content.";
    public static readonly Guid GeneralId = Guid.Parse("2c95a96b-b8ca-4dc7-85a2-8cfc580aa009");
    public int ConfigVersion { get; set; } = 1;
    public string AccessDeniedMessage { get; set; } = DefaultMessage;
    public Guid DefaultPositionId { get; set; } = GeneralId;
    public Position[] Positions { get; set; } = SeedPositions();
    public UserAssignment[] Assignments { get; set; } = [];
    public RestrictedLibrary[] RestrictedLibraries { get; set; } = [];
    public bool LogAllowedPlayback { get; set; }
    public bool AdministratorsAreSuperAdmin { get; set; } = true;
    public bool KickActiveSessionsOnRevoke { get; set; } = true;
    public int AuditRetentionDays { get; set; } = 30;
    public int AuditMaxEntries { get; set; } = 10000;

    private static Position[] SeedPositions()
    {
        string[] names = ["Super Admin", "Administrator", "Principal", "Teacher", "Senior Member", "Junior Member", "Member", "Guest", "General User"];
        return names.Select((name, index) => new Position
        {
            Id = Guid.Parse($"2c95a96b-b8ca-4dc7-85a2-8cfc580aa00{index + 1}"),
            Name = name,
            Rank = index,
            IsBuiltIn = true,
            FullAccess = index == 0
        }).ToArray();
    }
}

public class Position
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int Rank { get; set; }
    public bool IsBuiltIn { get; set; }
    public bool FullAccess { get; set; }
    public LibraryPermission[] Permissions { get; set; } = [];
}

public class LibraryPermission
{
    public Guid LibraryId { get; set; }
    public bool CanPlay { get; set; }
}

public class UserAssignment
{
    public Guid UserId { get; set; }
    public Guid PositionId { get; set; }
    public string LastKnownUserName { get; set; } = "";
    public Guid AssignedBy { get; set; }
    public DateTime AssignedAtUtc { get; set; }
}

public class RestrictedLibrary
{
    public Guid LibraryId { get; set; }
    public string LastKnownName { get; set; } = "";
}

