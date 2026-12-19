using System.Text.Json;
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.IronLock.Audit;

public record AuditEntry(DateTime TimestampUtc, string EventType, Guid UserId, Guid ItemId, string Detail, Guid ActorId, string ActorName, string UserName);

public sealed class AuditService(ILogger<AuditService> logger)
{
    private readonly object _gate = new();
    private readonly ConcurrentDictionary<string, DateTime> _recent = new();
    private int _entryCount = -1;
    private DateTime _lastPruneUtc = DateTime.MinValue;

    public void Write(string type, Guid user, Guid item, string detail, Guid actor = default, string actorName = "", string userName = "")
    {
        try
        {
            var now = DateTime.UtcNow;
            if (type is "PlaybackDenied" or "PlaybackAllowed")
            {
                var key = $"{type}:{user}:{item}:{detail}";
                lock (_gate)
                {
                    if (_recent.TryGetValue(key, out var last) && now - last < TimeSpan.FromSeconds(30)) return;
                    if (_recent.Count > 10000) _recent.Clear();
                    _recent[key] = now;
                }
            }
            lock (_gate)
            {
                var plugin = Plugin.Instance ?? throw new InvalidOperationException();
                var folder = plugin.DataFolderPath;
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, "audit.jsonl");
                if (_entryCount < 0) _entryCount = File.Exists(path) ? File.ReadLines(path).Count() : 0;
                File.AppendAllText(path, JsonSerializer.Serialize(new AuditEntry(now, type, user, item, detail, actor, actorName, userName)) + Environment.NewLine);
                _entryCount++;
                var config = plugin.Configuration;
                if (_entryCount > Math.Clamp(config.AuditMaxEntries, 100, 100000) ||
                    now - _lastPruneUtc > TimeSpan.FromHours(1) || type == "SettingsChanged")
                {
                    var cutoff = now.AddDays(-Math.Clamp(config.AuditRetentionDays, 1, 365));
                    var lines = File.ReadLines(path).Select(line => (Line: line, Entry: Parse(line)))
                        .Where(x => x.Entry is not null && x.Entry.TimestampUtc >= cutoff)
                        .TakeLast(Math.Clamp(config.AuditMaxEntries, 100, 100000)).Select(x => x.Line).ToArray();
                    File.WriteAllLines(path + ".tmp", lines);
                    File.Move(path + ".tmp", path, true);
                    _entryCount = lines.Length;
                    _lastPruneUtc = now;
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError("IRON LOCK audit write failed: {ErrorType}", ex.GetType().Name);
        }
    }

    public IReadOnlyList<AuditEntry> Read()
    {
        lock (_gate)
        {
            var path = Path.Combine(Plugin.Instance?.DataFolderPath ?? throw new InvalidOperationException(), "audit.jsonl");
            return File.Exists(path) ? File.ReadLines(path).Select(Parse).Where(x => x is not null).Cast<AuditEntry>().Reverse().ToArray() : [];
        }
    }

    private static AuditEntry? Parse(string line)
    {
        try { return JsonSerializer.Deserialize<AuditEntry>(line); }
        catch (JsonException) { return null; }
    }
}
