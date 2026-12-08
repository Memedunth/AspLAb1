using System.Diagnostics;
using AspLAb1.Gravity.Data;
using Microsoft.EntityFrameworkCore;

namespace AspLAb1.Services;

public record LoadingBenchmarkRow(
    string Variant,
    string Description,
    int QueryCount,
    double ElapsedMs,
    int AuthorsLoaded,
    int RelatedBooksLoaded,
    List<string> SqlQueries);

public record LoadingBenchmarkReport(
    int BookId,
    string? BookTitle,
    List<LoadingBenchmarkRow> DetailsComparison,
    List<LoadingBenchmarkRow> List20Comparison);

public class LoadingBenchmarkService
{
    private readonly string _connectionString;

    public LoadingBenchmarkService(IConfiguration cfg) =>
        _connectionString = cfg.GetConnectionString("Gravity")!;

    private GravityContext CreateContext(SqlQueryCounterInterceptor interceptor, bool lazyLoading)
    {
        var builder = new DbContextOptionsBuilder<GravityContext>()
            .UseSqlite(_connectionString)
            .AddInterceptors(interceptor);

        if (lazyLoading)
        {
            builder.UseLazyLoadingProxies();
        }

        return new GravityContext(builder.Options);
    }

    public async Task<LoadingBenchmarkReport?> RunAsync(int bookId)
    {
        var detailsRows = new List<LoadingBenchmarkRow>();
        string? title = null;

        // 1. Eager (Single Query)
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: false);
            var sw = Stopwatch.StartNew();
            var book = await ctx.Books
                .AsNoTrackingWithIdentityResolution()
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors).ThenInclude(a => a.Books)
                .FirstOrDefaultAsync(b => b.BookId == bookId);
            sw.Stop();

            if (book == null) return null;
            title = book.Title;

            detailsRows.Add(new LoadingBenchmarkRow(
                "Eager (Single Query)",
                "Include + ThenInclude jako jedno zapytanie z JOIN (ryzyko iloczynu kartezjańskiego)",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                book.Authors.Count,
                book.Authors.Sum(a => a.Books.Count),
                counter.Queries));
        }

        // 2. Eager (AsSplitQuery)
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: false);
            var sw = Stopwatch.StartNew();
            var book = await ctx.Books
                .AsNoTrackingWithIdentityResolution()
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors).ThenInclude(a => a.Books)
                .AsSplitQuery()
                .FirstOrDefaultAsync(b => b.BookId == bookId);
            sw.Stop();

            detailsRows.Add(new LoadingBenchmarkRow(
                "Eager (AsSplitQuery)",
                "Include + ThenInclude + AsSplitQuery (stała liczba osobnych zapytań, bez duplikacji wierszy)",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                book!.Authors.Count,
                book.Authors.Sum(a => a.Books.Count),
                counter.Queries));
        }

        // 3. Explicit Loading
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: false);
            var sw = Stopwatch.StartNew();
            var book = await ctx.Books.FirstAsync(b => b.BookId == bookId);
            await ctx.Entry(book).Reference(b => b.Language).LoadAsync();
            await ctx.Entry(book).Reference(b => b.Publisher).LoadAsync();
            await ctx.Entry(book).Collection(b => b.Authors).LoadAsync();
            foreach (var author in book.Authors)
            {
                await ctx.Entry(author).Collection(a => a.Books).LoadAsync();
            }
            sw.Stop();

            detailsRows.Add(new LoadingBenchmarkRow(
                "Explicit loading",
                "Jawne Entry().Reference/Collection().LoadAsync() – pełna kontrola, ale więcej zapytań niż Eager",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                book.Authors.Count,
                book.Authors.Sum(a => a.Books.Count),
                counter.Queries));
        }

        // 4. Lazy Loading (Proxies)
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: true);
            var sw = Stopwatch.StartNew();
            var book = await ctx.Books.FirstAsync(b => b.BookId == bookId);
            _ = book.Language?.LanguageName;
            _ = book.Publisher?.PublisherName;
            int authorsCount = book.Authors.Count;
            int relatedCount = 0;
            foreach (var author in book.Authors)
            {
                relatedCount += author.Books.Count;
            }
            sw.Stop();

            detailsRows.Add(new LoadingBenchmarkRow(
                "Lazy loading (Proxies)",
                "UseLazyLoadingProxies() – dociąganie przy każdym dostępie do właściwości virtual (N+1)",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                authorsCount,
                relatedCount,
                counter.Queries));
        }

        // Comparison for 20-book Index page (Part F table)
        var listRows = new List<LoadingBenchmarkRow>();

        // 20 books: Bez Include, bez lazy
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: false);
            var sw = Stopwatch.StartNew();
            _ = await ctx.Books.AsNoTracking().CountAsync();
            var items = await ctx.Books.AsNoTracking()
                .OrderBy(b => b.Title).ThenBy(b => b.BookId)
                .Take(20).ToListAsync();
            int authSum = items.Sum(b => b.Authors.Count);
            sw.Stop();

            listRows.Add(new LoadingBenchmarkRow(
                "Bez Include, bez lazy",
                "COUNT + lista 20 książek; relacje (Language, Publisher, Authors) pozostają puste",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                authSum,
                items.Count,
                counter.Queries));
        }

        // 20 books: Include + AsSplitQuery
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: false);
            var sw = Stopwatch.StartNew();
            _ = await ctx.Books.AsNoTracking().CountAsync();
            var items = await ctx.Books.AsNoTracking()
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors)
                .OrderBy(b => b.Title).ThenBy(b => b.BookId)
                .Take(20)
                .AsSplitQuery()
                .ToListAsync();
            int authSum = items.Sum(b => b.Authors.Count);
            sw.Stop();

            listRows.Add(new LoadingBenchmarkRow(
                "Include + AsSplitQuery",
                "COUNT + książka z JOIN (Language/Publisher) + 1 osobne zapytanie o autorów (stała liczba zapytań)",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                authSum,
                items.Count,
                counter.Queries));
        }

        // 20 books: Lazy loading (N+1)
        {
            var counter = new SqlQueryCounterInterceptor();
            await using var ctx = CreateContext(counter, lazyLoading: true);
            var sw = Stopwatch.StartNew();
            _ = await ctx.Books.CountAsync();
            var items = await ctx.Books
                .OrderBy(b => b.Title).ThenBy(b => b.BookId)
                .Take(20)
                .ToListAsync();
            int authSum = 0;
            foreach (var b in items)
            {
                _ = b.Language?.LanguageName;
                _ = b.Publisher?.PublisherName;
                authSum += b.Authors.Count;
            }
            sw.Stop();

            listRows.Add(new LoadingBenchmarkRow(
                "Lazy loading (problem N+1)",
                "Bez Include, z UseLazyLoadingProxies() – dodatkowe zapytania dla każdej książki na liście",
                counter.Queries.Count,
                sw.Elapsed.TotalMilliseconds,
                authSum,
                items.Count,
                counter.Queries));
        }

        return new LoadingBenchmarkReport(bookId, title, detailsRows, listRows);
    }
}
