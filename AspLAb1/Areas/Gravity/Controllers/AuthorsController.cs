using AspLAb1.Gravity.Data;
using AspLAb1.Gravity.Models;
using AspLAb1.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspLAb1.Areas.Gravity.Controllers;

[Area("Gravity")]
public class AuthorsController : Controller
{
    private readonly GravityContext _context;

    public AuthorsController(GravityContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int page = 1, string? search = null)
    {
        const int pageSize = 20;
        IQueryable<Author> q = _context.Authors.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            q = q.Where(a => EF.Functions.Like(a.AuthorName!, pattern));
        }

        var total = await q.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

        var items = await q
            .OrderBy(a => a.AuthorName)
            .ThenBy(a => a.AuthorId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuthorListItem(a.AuthorId, a.AuthorName, a.Books.Count))
            .ToListAsync();

        ViewBag.Search = search;
        return View(new PagedResult<AuthorListItem>(items, page, pageSize, total));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var author = await _context.Authors
            .AsNoTracking()
            .Include(a => a.Books)
            .FirstOrDefaultAsync(m => m.AuthorId == id);
        if (author == null) return NotFound();

        return View(author);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AuthorName")] Author author)
    {
        if (ModelState.IsValid)
        {
            _context.Add(author);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(author);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var author = await _context.Authors.FindAsync(id);
        if (author == null) return NotFound();
        return View(author);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("AuthorId,AuthorName")] Author author)
    {
        if (id != author.AuthorId) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(author);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AuthorExists(author.AuthorId)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(author);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var author = await _context.Authors
            .FirstOrDefaultAsync(m => m.AuthorId == id);
        if (author == null) return NotFound();

        return View(author);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var author = await _context.Authors.FindAsync(id);
        if (author == null) return NotFound();

        _context.Authors.Remove(author);
        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Usunięto autora „{author.AuthorName}”.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Nie można usunąć autora „{author.AuthorName}” – ma przypisane książki w bazie.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Index));
    }

    private bool AuthorExists(int id) => _context.Authors.Any(e => e.AuthorId == id);
}
