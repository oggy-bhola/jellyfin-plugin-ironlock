using System.Xml.Serialization;
using Jellyfin.Plugin.IronLock.Configuration;
using Jellyfin.Plugin.IronLock.Services;
using Jellyfin.Plugin.IronLock.Security;
using Xunit;

namespace Jellyfin.Plugin.IronLock.Tests;

public class AuthorizationTests
{
    private readonly Guid _library = Guid.NewGuid();
    private readonly Guid _user = Guid.NewGuid();

    private PluginConfiguration Config(bool play = false)
    {
        var config = new PluginConfiguration();
        config.RestrictedLibraries = [new() { LibraryId = _library }];
        var position = config.Positions.Single(p => p.Id == config.DefaultPositionId);
        position.Permissions = [new() { LibraryId = _library, CanPlay = play }];
        return config;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PlaybackDecisionsRespectLibraryPermission(bool play)
    {
        var config = Config(play);
        Assert.Equal(play, AuthorizationService.Decide(config, _user, [_library], "Play").Allowed);
    }

    [Fact]
    public void MissingUserAndInvalidConfigurationDeny()
    {
        var config = Config();
        Assert.False(AuthorizationService.Decide(config, Guid.Empty, [_library], "Play").Allowed);
        config.DefaultPositionId = Guid.Empty;
        Assert.False(AuthorizationService.Decide(config, _user, [_library], "Play").Allowed);
    }

    [Fact]
    public void AnyDeniedLibraryBlocksPlayback()
    {
        var config = Config(play:true);
        var other = Guid.NewGuid();
        config.RestrictedLibraries = [..config.RestrictedLibraries, new() { LibraryId = other }];
        Assert.False(AuthorizationService.Decide(config, _user, [_library, other], "Play").Allowed);
        Assert.True(AuthorizationService.Decide(config, _user, [_library], "Play").Allowed);
    }

    [Fact]
    public void AssignmentChangesTakeEffectImmediately()
    {
        var config = Config();
        config.Assignments = [new() { UserId = _user, PositionId = config.Positions.Single(p => p.FullAccess).Id }];
        Assert.True(AuthorizationService.Decide(config, _user, [_library], "Play").Allowed);
        config.Assignments = [];
        Assert.False(AuthorizationService.Decide(config, _user, [_library], "Play").Allowed);
    }

    [Fact]
    public void JellyfinAdministratorsAreSuperAdminByDefaultAndCanBeDisabled()
    {
        var config = Config();
        Assert.True(config.AdministratorsAreSuperAdmin);
        Assert.True(AuthorizationService.Decide(config, _user, [_library], "Play", isAdministrator: true).Allowed);
        config.AdministratorsAreSuperAdmin = false;
        Assert.False(AuthorizationService.Decide(config, _user, [_library], "Play", isAdministrator: true).Allowed);
    }

    [Fact]
    public void DefaultPositionDeniesRestrictedPlayback()
    {
        var config = Config();
        var position = Assert.Single(config.Positions, p => p.Id == config.DefaultPositionId);
        Assert.False(position.FullAccess);
        Assert.False(AuthorizationService.Decide(config, _user, [_library], "Play").Allowed);
    }

    [Fact]
    public void XmlRoundTripPreservesSeedPositions()
    {
        var config = Config();
        var serializer = new XmlSerializer(typeof(PluginConfiguration));
        using var stream = new MemoryStream();
        serializer.Serialize(stream, config);
        stream.Position = 0;
        var restored = (PluginConfiguration)serializer.Deserialize(stream)!;
        Assert.Equal(config.Positions.Length, restored.Positions.Length);
        Assert.Equal(config.DefaultPositionId, restored.DefaultPositionId);
        IronLockStore.Validate(restored);
    }

    [Theory]
    [InlineData("Videos", "GetVideoStream", true)]
    [InlineData("DynamicHls", "GetHlsVideoSegment", true)]
    [InlineData("HlsSegment", "GetHlsAudioSegmentLegacy", true)]
    [InlineData("Library", "GetDownload", true)]
    [InlineData("Items", "GetItems", false)]
    [InlineData("Session", "SendGeneralCommand", true)]
    [InlineData("Session", "SendFullGeneralCommand", true)]
    [InlineData("Session", "DisplayContent", true)]
    [InlineData("SyncPlay", "SyncPlayQueue", true)]
    [InlineData("SyncPlay", "SyncPlayPause", false)]
    [InlineData("SyncPlay", "SyncPlaySetPlaylistItem", true)]
    public void GuardClassifiesRoutes(string controller, string action, bool guarded) =>
        Assert.Equal(guarded, PlaybackGuardFilter.IsGuarded(controller, action));
}
