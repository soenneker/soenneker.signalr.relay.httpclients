using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Soenneker.SignalR.Relay.HttpClients.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.SignalR.Relay.HttpClients.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class SignalRRelayOpenApiHttpClientTests : HostedUnitTest
{
    private readonly ISignalRRelayOpenApiHttpClient _httpclient;

    public SignalRRelayOpenApiHttpClientTests(Host host) : base(host)
    {
        _httpclient = Resolve<ISignalRRelayOpenApiHttpClient>(true);
    }

    [Test]
    public async System.Threading.Tasks.Task SignsStatisticsForTheExactPath()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.MapGet("/api/stats", (HttpContext http) => http.Request.Headers.Authorization.ToString());
        await app.StartAsync();
        try
        {
            var settings = new ConfigurationBuilder().AddInMemoryCollection().Build();
            settings["Relay:Endpoint"] = app.Urls.Single();
            settings["Relay:AccessKey"] = new string('x', 32);
            using var transport = new SignalRRelayOpenApiHttpClient(settings);
            var client = await transport.Get();
            string header = await client.GetStringAsync("/api/stats");
            await Assert.That(header.StartsWith("Bearer ")).IsTrue();
            var jwt = new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(header[7..]);
            await Assert.That(jwt.Audiences.Single()).IsEqualTo("http://127.0.0.1/api/stats");
        }
        finally { await app.StopAsync(); }
    }

    [Test]
    public async System.Threading.Tasks.Task RejectsRequestsOutsideTheConfiguredOrigin()
    {
        var client = await _httpclient.Get();
        await Assert.That(async () => await client.GetAsync("https://other.invalid/api/hubs/test/:send"))
            .Throws<System.InvalidOperationException>();
    }
}
