using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using ZeroData.Core;

namespace ZeroData.Sql
{
    public static partial class ZeroSqlExecutor
    {
        #region CommandDefinition Overloads

        public static IEnumerable<T> Query<T>(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.Query<T>(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                converters);
        }

        public static Task<IEnumerable<T>> QueryAsync<T>(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.QueryAsync<T>(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                command.CancellationToken,
                converters);
        }

        public static IEnumerable<object> Query(
            this IDbConnection connection,
            Type type,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.Query(
                type,
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                converters);
        }

        public static Task<IEnumerable<object>> QueryAsync(
            this IDbConnection connection,
            Type type,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.QueryAsync(
                type,
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                command.CancellationToken,
                converters);
        }

        public static T? QueryFirstOrDefault<T>(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.QueryFirstOrDefault<T>(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                converters);
        }

        public static Task<T?> QueryFirstOrDefaultAsync<T>(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.QueryFirstOrDefaultAsync<T>(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                command.CancellationToken,
                converters);
        }

        public static int Execute(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.Execute(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                converters);
        }

        public static Task<int> ExecuteAsync(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.ExecuteAsync(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                command.CancellationToken,
                converters);
        }

        public static T? ExecuteScalar<T>(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.ExecuteScalar<T>(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                converters);
        }

        public static Task<T> ExecuteScalarAsync<T>(
            this IDbConnection connection,
            CommandDefinition command,
            ValueConverterCollection? converters = null)
        {
            return connection.ExecuteScalarAsync<T>(
                command.CommandText,
                command.Parameters,
                command.Transaction,
                command.CommandTimeout,
                command.CommandType,
                command.CancellationToken,
                converters);
        }

        #endregion
    }
}
