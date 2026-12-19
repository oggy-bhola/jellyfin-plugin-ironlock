using System.Collections.Concurrent;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;

namespace Jellyfin.Plugin.IronLock.Services;

/// <summary>Best-effort push of the configured denial text to connected clients that advertise DisplayMessage.</summary>
public sealed class AccessDeniedNotifier(ISessionManager sessions)
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(20);
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _lastSent = new();

    public async Task NotifyAsync(Guid userId, string message)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(message)) return;

        var now = DateTimeOffset.UtcNow;
        while (true)
        {
            if (_lastSent.TryGetValue(userId, out var last))
            {
                if (now - last < Cooldown) return;
                if (_lastSent.TryUpdate(userId, now, last)) break;
            }
            else if (_lastSent.TryAdd(userId, now)) break;
        }

        try
        {
            var supportsMessages = sessions.Sessions.Any(session =>
                session.UserId == userId && session.SupportedCommands.Contains(GeneralCommandType.DisplayMessage));
            if (!supportsMessages) return;

            var command = new GeneralCommand { Name = GeneralCommandType.DisplayMessage };
            command.Arguments["Header"] = "Access denied";
            command.Arguments["Text"] = message;
            command.Arguments["TimeoutMs"] = "10000";
            await sessions.SendMessageToUserSessions([userId], SessionMessageType.GeneralCommand, command, CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Some Jellyfin clients do not support display commands; the HTTP 403 remains authoritative.
        }
    }
}
