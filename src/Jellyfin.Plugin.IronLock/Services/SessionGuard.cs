using Jellyfin.Plugin.IronLock.Audit;
using Jellyfin.Plugin.IronLock.Security;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Jellyfin.Plugin.IronLock.Services;

public sealed class SessionGuard(ISessionManager sessions, IServiceScopeFactory scopes, IronLockStore store, AuditService audit) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        sessions.PlaybackStart += OnPlaybackStart;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        sessions.PlaybackStart -= OnPlaybackStart;
        return Task.CompletedTask;
    }

    private void OnPlaybackStart(object? sender, PlaybackProgressEventArgs e)
    {
        if (e.Session is not null) _ = CheckSessionAsync(e.Session, e.Item?.Id ?? Guid.Empty);
    }

    public async Task RecheckAsync()
    {
        foreach (var session in sessions.Sessions.ToArray())
        {
            var item = session.FullNowPlayingItem?.Id ?? session.NowPlayingItem?.Id ?? Guid.Empty;
            if (item != Guid.Empty) await CheckSessionAsync(session, item).ConfigureAwait(false);
        }
    }

    private async Task CheckSessionAsync(SessionInfo session, Guid item)
    {
        try
        {
            var config = store.Snapshot();
            if (!config.KickActiveSessionsOnRevoke || config.RestrictedLibraries.Length == 0 || item == Guid.Empty) return;
            using var scope = scopes.CreateScope();
            var resolver = scope.ServiceProvider.GetRequiredService<ItemResolver>();
            var ids = session.AdditionalUsers.Select(u => u.UserId).Append(session.UserId).Distinct();
            if (ids.All(id => resolver.Check(config, id, item, "Play").Allowed)) return;
            await sessions.SendPlaystateCommand(string.Empty, session.Id,
                new PlaystateRequest { Command = PlaystateCommand.Stop }, CancellationToken.None).ConfigureAwait(false);
            audit.Write("SessionStopRequested", session.UserId, item, "Playback permission denied");
        }
        catch
        {
            audit.Write("AuthorizationError", session.UserId, item, "Session check failed");
        }
    }
}
