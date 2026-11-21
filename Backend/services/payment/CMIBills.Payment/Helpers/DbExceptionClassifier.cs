using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data.Common;
using Volo.Abp.Data;

namespace CMIBills.Payment.Helpers
{
    /// <summary>
    /// Tells apart database failures that are worth retrying from those that never will be.
    /// </summary>
    /// <remarks>
    /// Provider-agnostic on purpose: the module registers both Npgsql and Oracle, so this leans on
    /// <see cref="DbException.SqlState"/> (available since .NET 5) and on EF/ABP abstractions rather
    /// than on Npgsql or Oracle exception types.
    /// </remarks>
    public static class DbExceptionClassifier
    {
        /// <summary>SQLSTATE class 23 = integrity constraint violation.</summary>
        private const string IntegrityConstraintViolationClass = "23";

        /// <summary>
        /// PostgreSQL SQLSTATE 23505 = unique_violation, and nothing else. The rest of class 23 has
        /// its own distinct codes (23502 not_null, 23503 foreign_key, 23514 check), so 23505 is a
        /// safe exact match.
        /// </summary>
        private const string PostgresUniqueViolation = "23505";

        /// <summary>
        /// Oracle ORA-00001 = "unique constraint violated". Matched by error NUMBER, not SQLSTATE:
        /// Oracle reports the whole integrity class as the generic SQLSTATE 23000, which also covers
        /// NOT NULL, foreign key and check violations.
        /// </summary>
        private const int OracleUniqueViolationNumber = 1;

        private const string OracleExceptionTypeName = "Oracle.ManagedDataAccess.Client.OracleException";

        /// <summary>
        /// A failure that a later attempt has a real chance of getting past: a lost optimistic
        /// concurrency race, a lock/statement timeout, a dropped connection, a serialization
        /// failure. Explicitly NOT integrity violations - the data is wrong, retrying cannot help.
        /// </summary>
        public static bool IsTransient(Exception exception)
        {
            foreach (var e in Flatten(exception))
            {
                if (e is AbpDbConcurrencyException or DbUpdateConcurrencyException)
                {
                    return true;
                }

                if (e is TimeoutException)
                {
                    return true;
                }

                if (e is DbException dbException)
                {
                    // The data itself is rejected by the schema: permanent.
                    if (dbException.SqlState?.StartsWith(IntegrityConstraintViolationClass, StringComparison.Ordinal) == true)
                    {
                        return false;
                    }

                    // Anything else at the driver level (connection, timeout, deadlock,
                    // serialization) is worth another go.
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A unique-index violation, specifically. On the refund notify path this is not an error:
        /// it means a concurrent duplicate delivery of the same notification lost the insert race,
        /// which is the idempotent path.
        /// </summary>
        /// <remarks>
        /// Matched narrowly on purpose. Anything broader would swallow a genuine NOT NULL / foreign
        /// key / check violation and hand it back to CMI as a "duplicate, here is the recorded
        /// result" - a real bug silently disguised as an idempotent replay by its own error handler.
        /// </remarks>
        public static bool IsUniqueViolation(Exception exception)
        {
            foreach (var e in Flatten(exception))
            {
                if (e is not DbException dbException)
                {
                    continue;
                }

                // PostgreSQL: exact, dedicated code.
                if (string.Equals(dbException.SqlState, PostgresUniqueViolation, StringComparison.Ordinal))
                {
                    return true;
                }

                // Oracle: SQLSTATE is the generic 23000 for the whole integrity class, so the error
                // number is the only thing that identifies a unique violation. Read reflectively to
                // avoid a hard compile-time dependency on the Oracle client from a helper that both
                // providers share.
                if (IsOracleUniqueViolation(dbException))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsOracleUniqueViolation(DbException dbException)
        {
            if (dbException.GetType().FullName != OracleExceptionTypeName)
            {
                return false;
            }

            var numberProperty = dbException.GetType().GetProperty("Number");

            return numberProperty?.GetValue(dbException) is int number
                   && number == OracleUniqueViolationNumber;
        }

        private static IEnumerable<Exception> Flatten(Exception exception)
        {
            for (var e = exception; e != null; e = e.InnerException)
            {
                yield return e;
            }
        }
    }
}
