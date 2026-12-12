using System.Net;
using IPNetwork = System.Net.IPNetwork;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;

namespace LlamaShears.Api;

public static class PrivateNetworkForwardedHeadersExtensions
{
    private static readonly IPNetwork[] _privateNetworks =
    [
        new(IPAddress.Parse("10.0.0.0"), 8),
        new(IPAddress.Parse("172.16.0.0"), 12),
        new(IPAddress.Parse("192.168.0.0"), 16),
        new(IPAddress.Parse("fc00::"), 7),
        new(IPAddress.Parse("::ffff:10.0.0.0"), 104),
        new(IPAddress.Parse("::ffff:172.16.0.0"), 108),
        new(IPAddress.Parse("::ffff:192.168.0.0"), 112),
    ];

    public static IServiceCollection AddPrivateNetworkForwardedHeaders(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedProto
                | ForwardedHeaders.XForwardedHost
                | ForwardedHeaders.XForwardedPrefix;
            foreach (var network in _privateNetworks)
            {
                if (!options.KnownIPNetworks.Contains(network))
                {
                    options.KnownIPNetworks.Add(network);
                }
            }
        });
        return services;
    }

    public static IApplicationBuilder UsePrivateNetworkForwardedHeaders(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseForwardedHeaders();
    }
}
