using AspLAb1.Gravity.Data;
using AspLAb1.Gravity.Models;
using AspLAb1.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspLAb1.Areas.Gravity.Controllers;

[Area("Gravity")]
public class BooksController : Controller
{
    private readonly GravityContext _context;

    public BooksController(GravityContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int page = 1, string? search = null)
    {
        const int pageSize = 20;
        IQueryable<Book> q = _context.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            q = q.Where(b => EF.Functions.Like(b.Title!, pattern) ||
                             b.Authors.Any(a => EF.Functions.Like(a.AuthorName!, pattern)));
        }

        var total = await q.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

        var items = await q
            .Include(b => b.Language)
            .Include(b => b.Publisher)
            .Include(b => b.Authors)
            .OrderBy(b => b.Title)
            .ThenBy(b => b.BookId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsSplitQuery()
            .ToListAsync();

        ViewBag.Search = search;
        return View(new PagedResult<Book>(items, page, pageSize, total));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Books
            .AsNoTrackingWithIdentityResolution()
            .Include(b => b.Language)
            .Include(b => b.Publisher)
            .Include(b => b.Authors).ThenInclude(a => a.Books)
            .AsSplitQuery()
            .FirstOrDefaultAsync(m => m.BookId == id);
        if (book == null) return NotFound();

        var orderStats = await _context.OrderLines
            .AsNoTracking()
            .Where(ol => ol.BookId == id)
            .GroupBy(_ => 1)
            .Select(g => new BookOrderStats(
                g.Count(),
                g.Average(ol => ol.Price),
                g.Max(ol => ol.Order != null ? ol.Order.OrderDate : null)))
            .FirstOrDefaultAsync() ?? new BookOrderStats(0, null, null);

        ViewBag.OrderStats = orderStats;
        return View(book);
    }

    public async Task<IActionResult> Create()
    {
        await PopulateSelectListsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateSelectListsAsync(book.LanguageId, book.PublisherId);
        return View(book);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Books
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(b => b.BookId == id);
        if (book == null) return NotFound();

        await PopulateSelectListsAsync(book.LanguageId, book.PublisherId);
        return View(book);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
    {
        if (id != book.BookId) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(book);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BookExists(book.BookId)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        book.Authors = await _context.Authors
            .AsNoTracking()
            .Where(a => a.Books.Any(b => b.BookId == id))
            .ToListAsync();
        await PopulateSelectListsAsync(book.LanguageId, book.PublisherId);
        return View(book);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAuthor(int bookId, int authorId)
    {
        var book = await _context.Books
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(b => b.BookId == bookId);
        if (book == null) return NotFound();

        var author = book.Authors.FirstOrDefault(a => a.AuthorId == authorId);
        if (author != null)
        {
            book.Authors.Remove(author);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Odpięto autora „{author.AuthorName}” od książki.";
        }

        return RedirectToAction(nameof(Edit), new { id = bookId });
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var book = await _context.Books
            .Include(b => b.Language)
            .Include(b => b.Publisher)
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(m => m.BookId == id);
        if (book == null) return NotFound();

        return View(book);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await _context.Books
            .Include(b => b.Authors)
            .FirstOrDefaultAsync(b => b.BookId == id);
        if (book == null) return NotFound();

        book.Authors.Clear();
        _context.Books.Remove(book);

        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Usunięto książkę „{book.Title}”.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Nie można usunąć książki „{book.Title}” – występuje w zamówieniach.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateSelectListsAsync(int? selectedLanguageId = null, int? selectedPublisherId = null)
    {
        var languages = await _context.BookLanguages
            .AsNoTracking()
            .OrderBy(l => l.LanguageName)
            .ToListAsync();

        var publishers = await _context.Publishers
            .AsNoTracking()
            .OrderBy(p => p.PublisherName)
            .ToListAsync();

        ViewData["LanguageId"] = new SelectList(languages, "LanguageId", "LanguageName", selectedLanguageId);
        ViewData["PublisherId"] = new SelectList(publishers, "PublisherId", "PublisherName", selectedPublisherId);
    }

    private bool BookExists(int id) => _context.Books.Any(e => e.BookId == id);
}
