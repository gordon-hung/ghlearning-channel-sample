using ChannelSample.AppHost.Channels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

namespace ChannelSample.AppHost.UnitTest.Channels;

public class ChannelTests
{
	private static (IServiceProvider Provider, IChannelRepo Repo) CreateServices()
	{
		var repo = Substitute.For<IChannelRepo>();
		var provider = new ServiceCollection().AddSingleton(repo).BuildServiceProvider();
		return (provider, repo);
	}

	[Fact]
	public async Task SingleChannel_ProcessesPushedCommand()
	{
		var (provider, repo) = CreateServices();
		await using var channel = new SingleChannel(NullLogger<SingleChannel>.Instance, provider);
		var command = TestHelpers.Command(sequence: 3);

		await channel.PrepareAsync();
		await channel.PushCommandAsync(command);

		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Any());
		await repo.Received(1).InsertAsync("app", "hello", 3, command.MessageAt, Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task SingleChannel_PrepareAsync_IsIdempotent()
	{
		var (provider, repo) = CreateServices();
		await using var channel = new SingleChannel(NullLogger<SingleChannel>.Instance, provider);

		await channel.PrepareAsync();
		await channel.PrepareAsync();
		await channel.PushCommandAsync(TestHelpers.Command());

		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Any());
		await Task.Delay(1500);
		Assert.Single(repo.ReceivedCalls());
	}

	[Fact]
	public async Task SingleChannel_Dispose_RaisesDisposedAndRejectsCommands()
	{
		var (provider, _) = CreateServices();
		var channel = new SingleChannel(NullLogger<SingleChannel>.Instance, provider);
		var disposed = false;
		channel.Disposed += (_, _) => disposed = true;

		channel.Dispose();

		Assert.True(disposed);
		await Assert.ThrowsAnyAsync<Exception>(() => channel.PushCommandAsync(TestHelpers.Command()).AsTask());
	}

	[Fact]
	public async Task SingleChannel_WhenRepositoryFails_KeepsProcessing()
	{
		var (provider, repo) = CreateServices();
		repo.InsertAsync(Arg.Any<string>(), "boom", Arg.Any<int>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
			.Returns(Task.FromException(new InvalidOperationException("boom")));
		await using var channel = new SingleChannel(NullLogger<SingleChannel>.Instance, provider);

		await channel.PrepareAsync();
		await channel.PushCommandAsync(TestHelpers.Command(message: "boom", sequence: 1));
		await channel.PushCommandAsync(TestHelpers.Command(message: "ok", sequence: 2));

		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Count() == 2);
		await repo.Received(1).InsertAsync("app", "ok", 2, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task MultipleChannel_ProcessesPushedCommand()
	{
		var (provider, repo) = CreateServices();
		await using var channel = new MultipleChannel(
			NullLogger<MultipleChannel>.Instance,
			Options.Create(new ChannelSettingsOptions { Expiry = 60 }),
			provider,
			"key");

		await channel.PrepareAsync();
		await channel.PushCommandAsync(TestHelpers.Command(sequence: 5));

		Assert.Equal("key", channel.Key);
		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Any());
		await repo.Received(1).InsertAsync("app", "hello", 5, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task MultipleChannel_DisposesItselfWhenExpired()
	{
		var (provider, _) = CreateServices();
		var channel = new MultipleChannel(
			NullLogger<MultipleChannel>.Instance,
			Options.Create(new ChannelSettingsOptions { Expiry = 1 }),
			provider,
			"expiring");
		var disposed = false;
		channel.Disposed += (_, _) => disposed = true;

		await channel.PrepareAsync();

		await TestHelpers.WaitUntilAsync(() => disposed, TimeSpan.FromSeconds(5));
	}

	[Fact]
	public async Task MultipleChannel_ExtendExpiry_ResetsCountdown()
	{
		var (provider, _) = CreateServices();
		await using var channel = new MultipleChannel(
			NullLogger<MultipleChannel>.Instance,
			Options.Create(new ChannelSettingsOptions { Expiry = 3 }),
			provider,
			"extended");
		var disposed = false;
		channel.Disposed += (_, _) => disposed = true;

		await channel.PrepareAsync();
		for (var i = 0; i < 4; i++)
		{
			await Task.Delay(1000);
			channel.ExtendExpiry();
		}

		Assert.False(disposed);
	}
}
