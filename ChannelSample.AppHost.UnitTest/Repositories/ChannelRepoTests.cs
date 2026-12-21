using ChannelSample.AppHost.Repositories;

using Microsoft.Data.Sqlite;

using NSubstitute;

namespace ChannelSample.AppHost.UnitTest.Repositories;

public sealed class ChannelRepoTests : IDisposable
{
	private readonly SqliteConnection _connection = new("Data Source=:memory:");
	private readonly TimeProvider _timeProvider = Substitute.For<TimeProvider>();

	public ChannelRepoTests()
		=> _timeProvider.GetUtcNow().Returns(new DateTimeOffset(2026, 5, 6, 7, 8, 9, TimeSpan.Zero));

	public void Dispose() => _connection.Dispose();

	[Fact]
	public async Task InitialAsync_CreatesMessageTable()
	{
		var repo = new ChannelRepo(_connection, _timeProvider);

		await repo.InitialAsync();

		using var command = _connection.CreateCommand();
		command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'message'";
		Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
	}

	[Fact]
	public async Task InsertAsync_StoresMessage()
	{
		var repo = new ChannelRepo(_connection, _timeProvider);
		await repo.InitialAsync();
		var messageAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

		await repo.InsertAsync("app", "hello", 7, messageAt);

		using var command = _connection.CreateCommand();
		command.CommandText = "SELECT application, message, seq, message_at, created_at FROM message";
		using var reader = await command.ExecuteReaderAsync();
		Assert.True(await reader.ReadAsync());
		Assert.Equal("app", reader.GetString(0));
		Assert.Equal("hello", reader.GetString(1));
		Assert.Equal(7, reader.GetInt32(2));
		Assert.Equal(messageAt.ToString("O"), reader.GetString(3));
		Assert.Equal(_timeProvider.GetUtcNow().ToString("O"), reader.GetString(4));
		Assert.False(await reader.ReadAsync());
	}

	[Fact]
	public void QueryAsync_IsNotImplemented()
	{
		var repo = new ChannelRepo(_connection, _timeProvider);

		Assert.Throws<NotImplementedException>(() => repo.QueryAsync());
	}
}
