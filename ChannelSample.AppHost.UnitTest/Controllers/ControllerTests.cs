using System.Text.Json;

using ChannelSample.AppHost.Channels;
using ChannelSample.AppHost.Controllers;
using ChannelSample.AppHost.Models;
using ChannelSample.AppHost.ViewModels;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

namespace ChannelSample.AppHost.UnitTest.Controllers;

public class ControllerTests
{
	private static readonly DateTimeOffset Now = new(2026, 7, 8, 9, 10, 11, TimeSpan.Zero);

	private static (TimeProvider Time, ISequenceGeneratorUtil Sequence) CreateDependencies(int sequence)
	{
		var time = Substitute.For<TimeProvider>();
		time.GetUtcNow().Returns(Now);
		var util = Substitute.For<ISequenceGeneratorUtil>();
		util.GetNextIdForKey(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(sequence);
		return (time, util);
	}

	private static ControllerContext Context() => new() { HttpContext = new DefaultHttpContext() };

	[Fact]
	public async Task MultipleChannelController_First_PushesCommandAndExtendsExpiry()
	{
		var (time, util) = CreateDependencies(4);
		var dispatcher = Substitute.For<IMultipleDispatcher>();
		var controller = new MultipleChannelController(time, util) { ControllerContext = Context() };

		await controller.FirstPushCommandAsync(dispatcher, new MessageRequest { Message = "hi" });

		await dispatcher.Received(1).PushCommandAsync(
			new ChannelCommand("FirstPushCommandAsync", Now, "hi", 4), Arg.Any<CancellationToken>());
		dispatcher.Received(1).ExtendExpiry("FirstPushCommandAsync");
		await util.Received(1).GetNextIdForKey("FirstPushCommandAsync", Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task MultipleChannelController_Second_PushesCommandAndExtendsExpiry()
	{
		var (time, util) = CreateDependencies(9);
		var dispatcher = Substitute.For<IMultipleDispatcher>();
		var controller = new MultipleChannelController(time, util) { ControllerContext = Context() };

		await controller.SecondPushCommandAsync(dispatcher, new MessageRequest { Message = "yo" });

		await dispatcher.Received(1).PushCommandAsync(
			new ChannelCommand("SecondPushCommandAsync", Now, "yo", 9), Arg.Any<CancellationToken>());
		dispatcher.Received(1).ExtendExpiry("SecondPushCommandAsync");
	}

	[Fact]
	public async Task SingleChannelController_PushesCommandToChannel()
	{
		var (time, util) = CreateDependencies(2);
		var repo = Substitute.For<IChannelRepo>();
		var provider = new ServiceCollection().AddSingleton(repo).BuildServiceProvider();
		await using var channel = new SingleChannel(NullLogger<SingleChannel>.Instance, provider);
		await channel.PrepareAsync();
		var controller = new SingleChannelController(time, util) { ControllerContext = Context() };

		await controller.PushCommandAsync(channel, new MessageRequest { Message = "single" });

		await TestHelpers.WaitUntilAsync(() => repo.ReceivedCalls().Any());
		await repo.Received(1).InsertAsync("PushCommandAsync", "single", 2, Now, Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task InfoController_ReturnsHostEnvironmentAndSettings()
	{
		var environment = Substitute.For<IWebHostEnvironment>();
		environment.EnvironmentName.Returns("UnitTest");

		var result = await new InfoController().GetAsync(environment, Options.Create(new ChannelSettingsOptions { Expiry = 42 }));

		var json = JsonSerializer.SerializeToElement(result);
		Assert.Equal("UnitTest", json.GetProperty("Environment").GetString());
		Assert.Equal(Environment.MachineName, json.GetProperty("MachineName").GetString());
		Assert.Equal(42, json.GetProperty("ChannelSettingsOptions").GetProperty("Expiry").GetInt32());
	}
}
