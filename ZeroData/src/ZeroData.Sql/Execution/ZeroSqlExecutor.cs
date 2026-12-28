using System;
using System.Data;
using ZeroData.Core;
using ZeroData.Sql.Execution;

namespace ZeroData.Sql
{
    /// <summary>
    /// Ultra-high-performance native ADO.NET query execution and materialization engine.
    /// Drop-in sovereign replacement for Dapper in ZeroPlatform.
    /// Zero external dependencies, thread-safe, and fully async.
    /// </summary>
    public static partial class ZeroSqlExecutor
    {
        #region Command Setup Helper

        internal static IDbCommand PrepareCommand(
            IDbConnection connection,
            string sql,
            object? parameters,
            IDbTransaction? transaction,
            int? commandTimeout,
            CommandType? commandType,
            ValueConverterCollection? converters)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = sql;

            if (transaction != null)
                cmd.Transaction = transaction;

            if (commandTimeout.HasValue)
                cmd.CommandTimeout = commandTimeout.Value;

            if (commandType.HasValue)
                cmd.CommandType = commandType.Value;

            if (parameters != null)
                FastParameterBinder.Bind(cmd, parameters, converters);

            return cmd;
        }

        #endregion
    }
}
