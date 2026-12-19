using System.Text.RegularExpressions;
using Jellyfin.Plugin.IronLock.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.IronLock.Security;

// Legacy HLS endpoints can serve a filename unrelated to the item ID in the URL.
public sealed class LegacyHlsStartupFilter : IStartupFilter
{
    private static readonly Regex Legacy = new(@"/(?:videos|audio)/[^/]+/hls/", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            if (Legacy.IsMatch(context.Request.Path.Value ?? ""))
            {
                try
                {
                    var config = context.RequestServices.GetRequiredService<IronLockStore>().Snapshot();
                    if (config.RestrictedLibraries.Length > 0)
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(new { error = "ACCESS_DENIED", message = config.AccessDeniedMessage });
                        return;
                    }
                }
                catch
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
            }
            await nextMiddleware();
        });
        next(app);
    };
}

