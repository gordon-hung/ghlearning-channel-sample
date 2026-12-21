using ChannelSample.AppHost.Utils;

namespace ChannelSample.AppHost.UnitTest.Utils;

public class SequenceGeneratorUtilTests
{
	[Fact]
	public async Task GetNextIdForKey_IncrementsPerKey()
	{
		var util = new SequenceGeneratorUtil();
		var key = Guid.NewGuid().ToString();

		Assert.Equal(1, await util.GetNextIdForKey(key, CancellationToken.None));
		Assert.Equal(2, await util.GetNextIdForKey(key, CancellationToken.None));
		Assert.Equal(3, await util.GetNextIdForKey(key, CancellationToken.None));
	}

	[Fact]
	public async Task GetNextIdForKey_KeepsKeysIndependent()
	{
		var util = new SequenceGeneratorUtil();
		var first = Guid.NewGuid().ToString();
		var second = Guid.NewGuid().ToString();

		await util.GetNextIdForKey(first, CancellationToken.None);
		await util.GetNextIdForKey(first, CancellationToken.None);

		Assert.Equal(1, await util.GetNextIdForKey(second, CancellationToken.None));
	}

	[Fact]
	public async Task GetNextIdForKey_IsSafeUnderConcurrency()
	{
		var util = new SequenceGeneratorUtil();
		var key = Guid.NewGuid().ToString();

		var ids = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => util.GetNextIdForKey(key, CancellationToken.None)));

		Assert.Equal(Enumerable.Range(1, 50), ids.Order());
	}
}
