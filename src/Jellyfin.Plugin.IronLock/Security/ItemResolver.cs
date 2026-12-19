using Jellyfin.Plugin.IronLock.Configuration;
using Jellyfin.Plugin.IronLock.Services;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.IronLock.Security;

public sealed class ItemResolver(ILibraryManager library)
{
    public IReadOnlyCollection<Guid> Libraries(Guid itemId)
    {
        var item = library.GetItemById(itemId) ?? throw new InvalidOperationException("Item unavailable.");
        var ids = new HashSet<Guid> { item.Id };
        foreach (var ancestor in item.GetAncestorIds()) ids.Add(ancestor);
        foreach (var folder in library.GetCollectionFolders(item)) ids.Add(folder.Id);
        var libraries = library.GetVirtualFolders();
        var known = libraries.Where(l => Guid.TryParse(l.ItemId, out _)).ToArray();
        if (!string.IsNullOrWhiteSpace(item.Path) && Path.IsPathFullyQualified(item.Path))
        {
            var itemPath = Path.GetFullPath(item.Path);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            foreach (var lib in known)
            {
                foreach (var location in lib.Locations ?? [])
                {
                    if (string.IsNullOrWhiteSpace(location) || !Path.IsPathFullyQualified(location)) continue;
                    var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(location));
                    var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
                    if (itemPath.Equals(root, comparison) || itemPath.StartsWith(prefix, comparison))
                        ids.Add(Guid.Parse(lib.ItemId));
                }
            }
        }
        if (!known.Any(l => ids.Contains(Guid.Parse(l.ItemId))) && item is not CollectionFolder)
            throw new InvalidOperationException("Library could not be resolved.");
        return ids;
    }

    public Decision Check(PluginConfiguration config, Guid user, Guid itemId, string action, bool isAdministrator = false)
    {
        try
        {
            return AuthorizationService.Decide(config, user, Libraries(itemId), action, isAdministrator);
        }
        catch
        {
            return new(false, "Item or library could not be resolved");
        }
    }
}
