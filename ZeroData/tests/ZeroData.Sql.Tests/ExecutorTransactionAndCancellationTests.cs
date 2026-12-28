using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Xunit;
using ZeroData.Sql;

namespace ZeroData.Sql.Tests
{
    public sealed class ExecutorTransactionAndCancellationTests
    {
        private static SqliteConnection CreateConnection()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();
            connection.Execute("CREATE TABLE Items (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL);");
            return connection;
        }

        [Fact]
        public async Task Transactions_CommitAndRollbackAcrossSyncAndAsyncMethods()
        {
            using var connection = CreateConnection();

            using (var transaction = connection.BeginTransaction())
            {
                connection.Execute("INSERT INTO Items (Id, Name) VALUES (1, 'sync')", transaction: transaction);
                Assert.Equal(1, connection.Query<int>("SELECT Id FROM Items WHERE Id = 1", transaction: transaction).Single());
                transaction.Commit();
            }

            using (var transaction = connection.BeginTransaction())
            {
                await connection.ExecuteAsync("INSERT INTO Items (Id, Name) VALUES (2, 'async')", transaction: transaction);
                Assert.Equal(2, (await connection.QueryAsync<int>("SELECT Id FROM Items WHERE Id = 2", transaction: transaction)).Single());
                transaction.Rollback();
            }

            Assert.Equal(1, connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Items"));
            Assert.Equal(1, connection.Query<int>("SELECT Id FROM Items").Single());
        }

        [Fact]
        public async Task PreCanceledTokensCancelAsyncOperations()
        {
            using var connection = CreateConnection();
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.QueryAsync<int>("SELECT 1", cancellationToken: cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.ExecuteAsync("SELECT 1", cancellationToken: cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.ExecuteScalarAsync<int>("SELECT 1", cancellationToken: cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connection.QueryDataFrameAsync("SELECT 1", cancellationToken: cts.Token));
        }

        [Fact]
        public async Task CommandDefinitions_RoundTripParametersAndScalars()
        {
            using var connection = CreateConnection();
            var insert = new CommandDefinition("INSERT INTO Items (Id, Name) VALUES (@Id, @Name)", new { Id = 7, Name = "command" });
            Assert.Equal(1, connection.Execute(insert));

            Assert.Equal(7, connection.Query<int>(new CommandDefinition("SELECT Id FROM Items WHERE Id = @Id", new { Id = 7 })).Single());
            Assert.Equal(7, (await connection.QueryAsync<int>(new CommandDefinition("SELECT Id FROM Items WHERE Id = @Id", new { Id = 7 }))).Single());
            Assert.Equal(7, connection.ExecuteScalar<int>(new CommandDefinition("SELECT Id FROM Items WHERE Name = @Name", new { Name = "command" })));
            Assert.Equal(7, await connection.ExecuteScalarAsync<int>(new CommandDefinition("SELECT Id FROM Items WHERE Name = @Name", new { Name = "command" })));
        }

        [Fact]
        public async Task StreamingMethodsRespectChunkSizeAndCancellation()
        {
            using var connection = CreateConnection();
            connection.Execute("INSERT INTO Items (Id, Name) VALUES (1, 'a'), (2, 'b'), (3, 'c'), (4, 'd'), (5, 'e')");

            var chunks = new System.Collections.Generic.List<System.Collections.Generic.IReadOnlyList<int>>();
            await foreach (var chunk in connection.QueryChunksAsync<int>("SELECT Id FROM Items ORDER BY Id", chunkSize: 2)) chunks.Add(chunk);
            Assert.Equal(new[] { 2, 2, 1 }, chunks.Select(chunk => chunk.Count).ToArray());
            var streamed = new System.Collections.Generic.List<int>();
            await foreach (var item in connection.QueryStreamAsync<int>("SELECT Id FROM Items ORDER BY Id")) streamed.Add(item);
            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, streamed);

            using var cts = new CancellationTokenSource();
            cts.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { await foreach (var _ in connection.QueryStreamAsync<int>("SELECT Id FROM Items", cancellationToken: cts.Token)) { } });
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => { await foreach (var _ in connection.QueryChunksAsync<int>("SELECT Id FROM Items", chunkSize: 2, cancellationToken: cts.Token)) { } });
        }
    }
}
