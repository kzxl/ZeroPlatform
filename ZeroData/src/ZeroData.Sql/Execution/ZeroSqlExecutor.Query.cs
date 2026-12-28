using System;
using System.Collections.Generic;
using System.Data;
using ZeroData.Core;
using ZeroData.Sql.Execution;

namespace ZeroData.Sql
{
    public static partial class ZeroSqlExecutor
    {
        #region Synchronous Query Methods

        /// <summary>
        /// Executes a query and materializes each row into an instance of T.
        /// </summary>
        public static IEnumerable<T> Query<T>(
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
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Executes a query returning untyped dynamic rows (ZeroRow).
        /// </summary>
        public static IEnumerable<dynamic> Query(
            this IDbConnection connection,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            ValueConverterCollection? converters = null)
        {
            return connection.Query<dynamic>(sql, param, transaction, commandTimeout, commandType, converters);
        }

        /// <summary>
        /// Executes a query and materializes each row into the given Type dynamically.
        /// </summary>
        public static IEnumerable<object> Query(
            this IDbConnection connection,
            Type type,
            string sql,
            object? param = null,
            IDbTransaction? transaction = null,
            int? commandTimeout = null,
            CommandType? commandType = null,
            ValueConverterCollection? converters = null)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));
            if (type == null) throw new ArgumentNullException(nameof(type));
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));

            bool wasClosed = connection.State == ConnectionState.Closed;
            if (wasClosed) connection.Open();

            try
            {
                using (var cmd = PrepareCommand(connection, sql, param, transaction, commandTimeout, commandType, converters))
                using (var reader = cmd.ExecuteReader())
                {
                    var results = new List<object>();
                    var materializer = EntityMaterializer.GetMaterializer(type, reader);
                    while (reader.Read())
                    {
                        results.Add(materializer(reader, converters));
                    }
                    return results;
                }
            }
            finally
            {
                if (wasClosed) connection.Close();
            }
        }

        /// <summary>
        /// Executes a query and returns the first row materialized to T, or default(T) if no rows found.
        /// </summary>
        public static T? QueryFirstOrDefault<T>(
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
                using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (reader.Read())
                    {
                        return EntityMaterializer.Materialize<T>(reader, converters);
                    }
                    return default;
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
