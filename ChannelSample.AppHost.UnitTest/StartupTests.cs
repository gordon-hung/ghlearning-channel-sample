using System.Net;
using System.Net.Http.Json;
using ChannelSample.AppHost.Channels;
using ChannelSample.AppHost.Controllers;
using ChannelSample.AppHost.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using OpenTelemetry.Instrumentation.AspNetCore;

namespace ChannelSample.AppHost.UnitTest;

public class StartupTests
{
	/// <summary>
	/// Hosts the real startup pipeline in memory: SQLite stays in memory and the OpenTelemetry exporter is never started.
	/// </summary>
	private sealed class IsolatedAppFactory(IChannelRepo? repo = null) : WebApplicationFactory<InfoController>
	{
		protected override void ConfigureWebHost(IWebHostBuilder builder)
			=> builder
				.UseEnvironment("Development")
				.UseSetting("ConnectionStrings:Sqlite", "Data Source=:memory:")
				.UseSetting("SERVICE_NAME", "channel-sample-tests")
				.UseSetting("OTLP_ENDPOINT_URL", "http://otel.invalid:4317/")
				.UseSetting("ChannelSettings:Expiry", "42")
				.ConfigureTestServices(services =>
				{
					var hostedServices = services
						.Where(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType?.Name != "GenericWebHostService")
						.ToArray();
					foreach (var hostedService in hostedServices)
					{
						services.Remove(hostedService);
					}

					if (repo is not null)
					{
						services.AddSingleton(repo);
					}
				});
	}

	[Theory]
	[InlineData("/live")]
	[InlineData("/healthz")]
	public async Task HealthEndpoints_ReturnHealthy(string path)
	{
		await using var factory = new IsolatedAppFactory();
		using var client = factory.CreateClient();

		Assert.Equal("Healthy", await client.GetStringAsync(path));
	}

	[Fact]
	public async Task OpenApi_DescribesTheChannelEndpoints()
	{
		await using var factory = new IsolatedAppFactory();
		using var client = factory.CreateClient();

		var document = await client.GetStringAsync("/openapi/v1.json");

		Assert.Contains("/api/SingleChannel", document, StringComparison.OrdinalIgnoreCase);
		Assert.Contains("/api/MultipleChannel/First", document, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public async Task Startup_CreatesTheMessageTable()
	{
		await using var factory = new IsolatedAppFactory();

		var connection = factory.Services.GetRequiredService<SqliteConnection>();
		using var command = connection.CreateCommand();
		command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'message'";

		Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
	}

	[Fact]
	public async Task Startup_BindsChannelSettings()
	{
		await using var factory = new IsolatedAppFactory();

		Assert.Equal(42, factory.Services.GetRequiredService<IOptions<ChannelSettingsOptions>>().Value.Expiry);
	}

	[Fact]
	public async Task SingleChannel_PostedMessageReachesTheRepository()
	{
		var repo = Substitute.For<IChannelRepo>();
		await using var factory = new IsolatedAppFactory(repo);
		using var client = factory.CreateClient();

		using var response = await client.PostAsJsonAsync("/api/singlechannel", new MessageRequest { Message = "hello" });

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Any(x => x.GetMethodInfo().Name == nameof(IChannelRepo.InsertAsync)));
		await repo.Received(1).InsertAsync("PushCommandAsync", "hello", Arg.Any<int>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
	}

	[Theory]
	[InlineData("/api/singlechannel", true)]
	[InlineData("/openapi/v1.json", false)]
	[InlineData("/swagger/index.html", false)]
	[InlineData("/healthz", false)]
	[InlineData("/api/events/raw", false)]
	[InlineData("/site.js", false)]
	[InlineData("/_vs/browserLink", false)]
	public async Task Tracing_SkipsInfrastructureRequests(string path, bool traced)
	{
		await using var factory = new IsolatedAppFactory();
		var filter = factory.Services.GetRequiredService<IOptionsMonitor<AspNetCoreTraceInstrumentationOptions>>().CurrentValue.Filter;
		var context = new DefaultHttpContext();
		context.Request.Path = path;

		Assert.Equal(traced, filter!(context));
	}
}
