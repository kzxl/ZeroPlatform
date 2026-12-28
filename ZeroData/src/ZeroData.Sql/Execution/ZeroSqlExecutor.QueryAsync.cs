using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ZeroData.Core;
using ZeroData.Sql.Execution;

namespace ZeroData.Sql
{
    public static partial class ZeroSqlExecutor
    {
        #region Asynchronous Query Methods

        /// <summary>
        /// Asynchronously executes a query and materializes each row into an instance of T.
        /// </summary>
        public static async Task<IEnumerable<T>> QueryAsync<T>(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            CancellationToken cancellationToken = default,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed)
            {
                if (connection is DbConnection dbConn)
                    await dbConn.OpenAsync(cancellationToken).ConfigureAwait(false);
                else
                    connection.Open();
            }

            try
            {
                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    if (cmd is DbCommand dbCmd)
                    {
                        using (var reader = await dbCmd.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken).ConfigureAwait(false))
                        {
                            var results = new List<T>();
                            var materializer = EntityMaterializer.GetMaterializer<T>(reader);
                            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                results.Add(materializer(reader, converters));
                            }
                            return results;
                        }
                    }
                    else
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            var results = new List<T>();
                            var materializer = EntityMaterializer.GetMaterializer<T>(reader);
                            while (reader.Read())
                            {
                                results.Add(materializer(reader, converters));
                            }
                            return results;
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Asynchronously streams query results one row at a time as an IAsyncEnumerable.
        /// Bypasses in-memory list allocations, maintaining a constant/flat memory footprint
        /// even when streaming millions of records.
        /// </summary>
        public static async IAsyncEnumerable<T> QueryStreamAsync<T>(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed)
            {
                if (connection is DbConnection dbConn)
                    await dbConn.OpenAsync(cancellationToken).ConfigureAwait(false);
                else
                    connection.Open();
            }

            try
            {
                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    if (cmd is DbCommand dbCmd)
                    {
                        using (var reader = await dbCmd.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken).ConfigureAwait(false))
                        {
                            var materializer = EntityMaterializer.GetMaterializer<T>(reader);
                            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                yield return materializer(reader, converters);
                            }
                        }
                    }
                    else
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            var materializer = EntityMaterializer.GetMaterializer<T>(reader);
                            while (reader.Read())
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                yield return materializer(reader, converters);
                            }
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Asynchronously streams query results in batches/chunks of the specified size.
        /// Ideal for high-throughput ETL, batch writing, and bulk pipelines.
        /// </summary>
        public static async IAsyncEnumerable<IReadOnlyList<T>> QueryChunksAsync<T>(
            this IDbConnection connection,
            string sql,
            int chunkSize = 5000,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            ValueConverterCollection? converters = null)
        {
            if (chunkSize <= 0) throw new ArgumentOutOfRangeException(nameof(chunkSize), "Chunk size must be greater than zero.");

            var chunk = new List<T>(chunkSize);
            await foreach (var item in connection.QueryStreamAsync<T>(sql, param, transaction, commandTimeout, commandType, cancellationToken, converters).ConfigureAwait(false))
            {
                chunk.Add(item);
                if (chunk.Count >= chunkSize)
                {
                    yield return chunk;
                    chunk = new List<T>(chunkSize);
                }
            }

            if (chunk.Count > 0)
            {
                yield return chunk;
            }
        }

        /// <summary>
        /// Asynchronously executes a query returning untyped dynamic rows (ZeroRow).
        /// </summary>
        public static Task<IEnumerable<dynamic>> QueryAsync(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            CancellationToken cancellationToken = default,
            ValueConverterCollection? converters = null)
        {
            return connection.QueryAsync<dynamic>(sql, param, transaction, commandTimeout, commandType, cancellationToken, converters);
        }

        /// <summary>
        /// Asynchronously executes a query and materializes each row into the given Type dynamically.
        /// </summary>
        public static async Task<IEnumerable<object>> QueryAsync(
            this IDbConnection connection,
            Type type,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            CancellationToken cancellationToken = default,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (type == null) throw new ArgumentNullException(nameof(type));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed)
            {
                if (connection is DbConnection dbConn)
                    await dbConn.OpenAsync(cancellationToken).ConfigureAwait(false);
                else
                    connection.Open();
            }

            try
            {
                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    if (cmd is DbCommand dbCmd)
                    {
                        using (var reader = await dbCmd.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken).ConfigureAwait(false))
                        {
                            var results = new List<object>();
                            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                results.Add(EntityMaterializer.Materialize(reader, type, converters));
                            }
                            return results;
                        }
                    }
                    else
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            var results = new List<object>();
                            while (reader.Read())
                            {
                                results.Add(EntityMaterializer.Materialize(reader, type, converters));
                            }
                            return results;
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Asynchronously executes a query and returns the first row materialized to T, or default(T) if no rows found.
        /// </summary>
        public static async Task<T?> QueryFirstOrDefaultAsync<T>(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            CancellationToken cancellationToken = default,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed)
            {
                if (connection is DbConnection dbConn)
                    await dbConn.OpenAsync(cancellationToken).ConfigureAwait(false);
                else
                    connection.Open();
            }

            try
            {
                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    if (cmd is DbCommand dbCmd)
                    {
                        using (var reader = await dbCmd.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false))
                        {
                            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                return EntityMaterializer.Materialize<T>(reader, converters);
                            }
                            return default;
                        }
                    }
                    else
                    {
                        using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
                        {
                            if (reader.Read())
                            {
                                return EntityMaterializer.Materialize<T>(reader, converters);
                            }
                            return default;
                        }
                    }
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        #endregion
    }
}
