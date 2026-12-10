using LinkShortener.Application.Links;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Infrastructure.Persistence;

public sealed class LinkRepository(LinksDbContext dbContext) : ILinkRepository
{
    public Task<ShortLink?> FindByNormalizedCodeAsync(
        string normalizedCode,
        CancellationToken cancellationToken)
    {
        return dbContext.ShortLinks
            .AsNoTracking()
            .SingleOrDefaultAsync(
                link => link.NormalizedCode == normalizedCode,
                cancellationToken);
    }

    public async Task<bool> IsCodeAvailableAsync(
        string normalizedCode,
        CancellationToken cancellationToken)
    {
        return !await dbContext.ShortLinks
            .AnyAsync(link => link.NormalizedCode == normalizedCode, cancellationToken);
    }

    public async Task<bool> TryAddAsync(
        ShortLink link,
        CancellationToken cancellationToken)
    {
        dbContext.ShortLinks.Add(link);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException sqliteException
                && IsUniqueConstraintViolation(sqliteException))
        {
            dbContext.Entry(link).State = EntityState.Detached;
            return false;
        }
    }

    public Task<int> IncrementAccessCountIfActiveAsync(
        string normalizedCode,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        return dbContext.ShortLinks
            .Where(link =>
                link.NormalizedCode == normalizedCode
                && (link.ExpiresAtUtc == null || link.ExpiresAtUtc > nowUtc))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    link => link.AccessCount,
                    link => link.AccessCount + 1),
                cancellationToken);
    }

    private static bool IsUniqueConstraintViolation(SqliteException exception)
    {
        return exception.SqliteErrorCode == 19
            && exception.SqliteExtendedErrorCode == 2067;
    }
}
