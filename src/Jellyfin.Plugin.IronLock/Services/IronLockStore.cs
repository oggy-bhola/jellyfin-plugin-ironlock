using System.Text.Json;
using Jellyfin.Plugin.IronLock.Configuration;

namespace Jellyfin.Plugin.IronLock.Services;

public sealed class IronLockStore
{
    private readonly object _gate = new();
    private static readonly JsonSerializerOptions Json = new();

    private static string Marker(Plugin plugin) => Path.Combine(plugin.DataFolderPath, "restrictions-enabled.marker");

    public PluginConfiguration Snapshot()
    {
        lock (_gate)
        {
            var plugin = Plugin.Instance ?? throw new InvalidOperationException("Plugin is not initialized.");
            var config = plugin.Configuration;
            Validate(config);
            var marker = Marker(plugin);
            if (File.Exists(marker) && config.RestrictedLibraries.Length == 0)
                throw new InvalidOperationException("Restriction configuration requires administrator recovery.");
            if (config.RestrictedLibraries.Length > 0 && !File.Exists(marker))
            {
                Directory.CreateDirectory(plugin.DataFolderPath);
                File.WriteAllText(marker, "IRON LOCK restrictions enabled");
            }
            return config;
        }
    }

    public PluginConfiguration Read()
    {
        lock (_gate)
        {
            var config = Plugin.Instance?.Configuration ?? throw new InvalidOperationException("Plugin is not initialized.");
            return Clone(config);
        }
    }

    public PluginConfiguration Save(PluginConfiguration config)
    {
        ValidateForSave(config);
        lock (_gate)
        {
            var plugin = Plugin.Instance ?? throw new InvalidOperationException("Plugin is not initialized.");
            var previous = Clone(plugin.Configuration);
            var marker = Marker(plugin);
            if (config.RestrictedLibraries.Length > 0)
            {
                Directory.CreateDirectory(plugin.DataFolderPath);
                File.WriteAllText(marker, "IRON LOCK restrictions enabled");
            }
            plugin.UpdateConfiguration(Clone(config));
            if (config.RestrictedLibraries.Length == 0 && File.Exists(marker)) File.Delete(marker);
            return previous;
        }
    }

    public static void ValidateForSave(PluginConfiguration config)
    {
        Validate(config);
    }

    public static PluginConfiguration Clone(PluginConfiguration config) =>
        JsonSerializer.Deserialize<PluginConfiguration>(JsonSerializer.Serialize(config, Json), Json)
        ?? throw new InvalidOperationException("Invalid configuration.");

    public static void Validate(PluginConfiguration c)
    {
        if (c.ConfigVersion != 1 || c.Positions is null || c.Assignments is null || c.RestrictedLibraries is null ||
            c.Positions.Length == 0 || c.Positions.Length > 200 || c.Positions.Any(p => p is null || p.Id == Guid.Empty || string.IsNullOrWhiteSpace(p.Name) || p.Name.Length > 100 || p.Permissions is null) ||
            c.Positions.Select(p => p.Id).Distinct().Count() != c.Positions.Length ||
            !c.Positions.Any(p => p.Id == c.DefaultPositionId) || !c.Positions.Any(p => p.FullAccess) ||
            c.Assignments.Any(a => a is null || a.UserId == Guid.Empty || !c.Positions.Any(p => p.Id == a.PositionId)) ||
            c.Assignments.Select(a => a.UserId).Distinct().Count() != c.Assignments.Length ||
            c.RestrictedLibraries.Any(l => l is null || l.LibraryId == Guid.Empty) ||
            c.RestrictedLibraries.Select(l => l.LibraryId).Distinct().Count() != c.RestrictedLibraries.Length ||
            c.Positions.Any(p => p.Permissions.Any(x => x is null || x.LibraryId == Guid.Empty) ||
                p.Permissions.Select(x => x.LibraryId).Distinct().Count() != p.Permissions.Length) ||
            string.IsNullOrWhiteSpace(c.AccessDeniedMessage) || c.AccessDeniedMessage.Length > 2000 ||
            c.AuditRetentionDays is < 1 or > 365 || c.AuditMaxEntries is < 100 or > 100000)
            throw new ArgumentException("Invalid configuration. Retain a default position and a full-access position.");
    }
}

