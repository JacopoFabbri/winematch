using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace WineMatch.ServiceDefaults.Persistence;

/// <summary>
/// Writes of one row that EF has no single statement for (insert or update, insert unless present), without SQL.
/// Inside a user transaction <c>SaveChanges</c> works on a savepoint: a failed insert rolls back to it and the
/// transaction goes on.
/// </summary>
public static class DbContextWriteExtensions
{
    /// <summary>SQLSTATE of a duplicate key (PostgreSQL <c>unique_violation</c>).</summary>
    private const string UniqueViolationState = "23505";

    /// <summary>
    /// Updates the row with <paramref name="update"/> (an <c>ExecuteUpdateAsync</c> on its key, returning the rows
    /// updated); with no row, inserts <paramref name="row"/>. When another writer inserts the same key in between,
    /// the insert fails and the update runs again on that row: increments written as <c>x =&gt; x.N + 1</c> are never lost.
    /// </summary>
    public static async Task UpsertAsync<T>(this DbContext db, T row, Func<CancellationToken, Task<int>> update, CancellationToken ct)
        where T : class
    {
        if (await update(ct) > 0)
        {
            return;
        }

        if (!await db.TryInsertAsync(row, ct))
        {
            await update(ct);
        }
    }

    /// <summary>Inserts <paramref name="row"/> unless a row with its key exists. Returns whether it inserted it.</summary>
    public static async Task<bool> TryInsertAsync<T>(this DbContext db, T row, CancellationToken ct)
        where T : class
    {
        var entry = db.Set<T>().Add(row);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return false;
        }
        finally
        {
            entry.State = EntityState.Detached;
        }
    }

    /// <summary>The save failed on a duplicate key.</summary>
    public static bool IsUniqueViolation(this DbUpdateException ex)
    {
        return ex.InnerException is DbException { SqlState: UniqueViolationState };
    }
}
