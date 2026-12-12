using System.Net;
using LlamaShears.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LlamaShears.UnitTests.Api;

public sealed class PrivateNetworkForwardedHeadersTests
{
    [Test]
    [Arguments("10.1.2.3")]
    [Arguments("172.16.0.1")]
    [Arguments("172.31.255.254")]
    [Arguments("192.168.50.4")]
    [Arguments("fd00::1")]
    [Arguments("::ffff:10.9.8.7")]
    public async Task PrivateProxyRewritesForProtoHostAndPrefix(string proxy)
    {
        var context = await InvokeAsync(proxy);

        await Assert.That(context.Connection.RemoteIpAddress).IsEqualTo(IPAddress.Parse("203.0.113.8"));
        await Assert.That(context.Request.Scheme).IsEqualTo("https");
        await Assert.That(context.Request.Host.Host).IsEqualTo("shears.example");
        await Assert.That(context.Request.PathBase.Value).IsEqualTo("/llama");
    }

    [Test]
    [Arguments("8.8.8.8")]
    [Arguments("172.15.255.255")]
    [Arguments("172.32.0.1")]
    [Arguments("11.0.0.1")]
    [Arguments("2001:db8::1")]
    public async Task PublicPeerIgnoresForwardedHeaders(string peer)
    {
        var context = await InvokeAsync(peer);

        await Assert.That(context.Connection.RemoteIpAddress).IsEqualTo(IPAddress.Parse(peer));
        await Assert.That(context.Request.Scheme).IsEqualTo("http");
        await Assert.That(context.Request.Host.Host).IsEqualTo("internal");
        await Assert.That(context.Request.PathBase.HasValue).IsFalse();
    }

    [Test]
    public async Task LoopbackStillTrustsForwardedHeaders()
    {
        var context = await InvokeAsync("127.0.0.1");

        await Assert.That(context.Request.Scheme).IsEqualTo("https");
        await Assert.That(context.Connection.RemoteIpAddress).IsEqualTo(IPAddress.Parse("203.0.113.8"));
    }

    private static async Task<HttpContext> InvokeAsync(string remote)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPrivateNetworkForwardedHeaders();
        await using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("internal", 8080);
        context.Request.Headers["X-Forwarded-For"] = "203.0.113.8";
        context.Request.Headers["X-Forwarded-Proto"] = "https";
        context.Request.Headers["X-Forwarded-Host"] = "shears.example";
        context.Request.Headers["X-Forwarded-Prefix"] = "/llama";

        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask,
            provider.GetRequiredService<ILoggerFactory>(),
            provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>());
        await middleware.Invoke(context);
        return context;
    }
}
