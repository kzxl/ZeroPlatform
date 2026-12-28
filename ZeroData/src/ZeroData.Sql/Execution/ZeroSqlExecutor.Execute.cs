using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using ZeroData.Core;
using ZeroData.Sql.Execution;

namespace ZeroData.Sql
{
    public static partial class ZeroSqlExecutor
    {
        #region Execute & ExecuteScalar Methods

        /// <summary>
        /// Executes a SQL statement, returning the number of affected rows.
        /// </summary>
        public static int Execute(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed) connection.Open();

            try
            {
                if (param is System.Collections.IEnumerable enumerable
                    && !(param is string)
                    && !(param is byte[])
                    && !(param is IDictionary<string, object>)
                    && !(param is System.Collections.IDictionary))
                {
                    int total = 0;
                    foreach (var item in enumerable)
                    {
                        using (var cmd = PrepareCommand(connection, sql, item, transaction, commandTimeout, commandType, converters))
                        {
                            total += cmd.ExecuteNonQuery();
                        }
                    }
                    return total;
                }

                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    return cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Asynchronously executes a SQL statement, returning the number of affected rows.
        /// </summary>
        public static async Task<int> ExecuteAsync(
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
                if (param is System.Collections.IEnumerable enumerable
                    && !(param is string)
                    && !(param is byte[])
                    && !(param is IDictionary<string, object>)
                    && !(param is System.Collections.IDictionary))
                {
                    int total = 0;
                    foreach (var item in enumerable)
                    {
                        using (var cmd = PrepareCommand(connection, sql, item, transaction, commandTimeout, commandType, converters))
                        {
                            if (cmd is DbCommand dbCmd)
                                total += await dbCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                            else
                                total += cmd.ExecuteNonQuery();
                        }
                    }
                    return total;
                }

                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    if (cmd is DbCommand dbCmd)
                        return await dbCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    return cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Executes a query and returns the first column of the first row converted to T.
        /// </summary>
        public static T? ExecuteScalar<T>(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed) connection.Open();

            try
            {
                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                {
                    var result = cmd.ExecuteScalar();
                    if (result == null || result is DBNull)
                        return default;

                    if (converters != null && converters.HasConverter(typeof(T)))
                    {
                        return (T?)converters.ConvertFromDb(result, typeof(T));
                    }

                    return FastConvert.ChangeType<T>(result);
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Asynchronously executes a query and returns the first column of the first row converted to T.
        /// </summary>
        public static async Task<T?> ExecuteScalarAsync<T>(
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
                    object? result;
                    if (cmd is DbCommand dbCmd)
                        result = await dbCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    else
                        result = cmd.ExecuteScalar();

                    if (result == null || result is DBNull)
                        return default;

                    if (converters != null && converters.HasConverter(typeof(T)))
                    {
                        return (T?)converters.ConvertFromDb(result, typeof(T));
                    }

                    return FastConvert.ChangeType<T>(result);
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
