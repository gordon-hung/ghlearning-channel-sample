using ChannelSample.AppHost.Dispatchers;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

namespace ChannelSample.AppHost.UnitTest.Dispatchers;

public class MultipleDispatcherTests
{
	private static (IServiceProvider Provider, IChannelRepo Repo) CreateServices(int expiry = 60)
	{
		var repo = Substitute.For<IChannelRepo>();
		var provider = new ServiceCollection()
			.AddLogging()
			.Configure<ChannelSettingsOptions>(_ => { })
			.AddSingleton(Microsoft.Extensions.Options.Options.Create(new ChannelSettingsOptions { Expiry = expiry }))
			.AddSingleton(repo)
			.BuildServiceProvider();
		return (provider, repo);
	}

	[Fact]
	public async Task PushCommandAsync_RoutesCommandsByApplication()
	{
		var (provider, repo) = CreateServices();
		await using var dispatcher = new MultipleDispatcher(provider);

		await dispatcher.PushCommandAsync(TestHelpers.Command(application: "first", sequence: 1));
		await dispatcher.PushCommandAsync(TestHelpers.Command(application: "second", sequence: 1));

		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Count() == 2);
		await repo.Received(1).InsertAsync("first", "hello", 1, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
		await repo.Received(1).InsertAsync("second", "hello", 1, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public void ExtendExpiry_ForUnknownApplication_DoesNothing()
	{
		var (provider, _) = CreateServices();
		using var dispatcher = new MultipleDispatcher(provider);

		var exception = Record.Exception(() => dispatcher.ExtendExpiry("unknown"));

		Assert.Null(exception);
	}

	[Fact]
	public async Task PushCommandAsync_AfterChannelExpired_CreatesNewChannel()
	{
		var (provider, repo) = CreateServices(expiry: 3);
		await using var dispatcher = new MultipleDispatcher(provider);

		await dispatcher.PushCommandAsync(TestHelpers.Command(application: "app", sequence: 1));
		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Any());
		await Task.Delay(3500);
		await dispatcher.PushCommandAsync(TestHelpers.Command(application: "app", sequence: 2));

		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Count() == 2);
		await repo.Received(1).InsertAsync("app", "hello", 2, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task PushCommandAsync_AfterDispose_Throws()
	{
		var (provider, _) = CreateServices();
		var dispatcher = new MultipleDispatcher(provider);
		dispatcher.Dispose();

		await Assert.ThrowsAnyAsync<ObjectDisposedException>(() => dispatcher.PushCommandAsync(TestHelpers.Command()).AsTask());
	}
}
