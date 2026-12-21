using ChannelSample.AppHost.Models;

namespace ChannelSample.AppHost.UnitTest;

internal static class TestHelpers
{
	/// <summary>
	/// Polls <paramref name="condition"/> until it is true or the timeout expires.
	/// The channels process commands on a background task with a one-second delay.
	/// </summary>
	public static async Task WaitUntilAsync(Func<bool> condition, TimeSpan? timeout = null)
	{
		var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(10));
		while (!condition())
		{
			if (DateTime.UtcNow > deadline)
			{
				throw new TimeoutException("The condition was not met in time.");
			}
			await Task.Delay(50);
		}
	}

	public static ChannelCommand Command(string application = "app", string message = "hello", int sequence = 1)
		=> new(application, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), message, sequence);
}
