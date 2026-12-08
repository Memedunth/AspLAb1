using AspLAb1.Gravity.Data;
using AspLAb1.Gravity.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspLAb1.Areas.Gravity.Controllers;

[Area("Gravity")]
public class BookLanguagesController : Controller
{
    private readonly GravityContext _context;

    public BookLanguagesController(GravityContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.BookLanguages.ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var bookLanguage = await _context.BookLanguages
            .FirstOrDefaultAsync(m => m.LanguageId == id);
        if (bookLanguage == null) return NotFound();

        return View(bookLanguage);
    }

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("LanguageCode,LanguageName")] BookLanguage bookLanguage)
    {
        if (ModelState.IsValid)
        {
            _context.Add(bookLanguage);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(bookLanguage);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var bookLanguage = await _context.BookLanguages.FindAsync(id);
        if (bookLanguage == null) return NotFound();
        return View(bookLanguage);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("LanguageId,LanguageCode,LanguageName")] BookLanguage bookLanguage)
    {
        if (id != bookLanguage.LanguageId) return NotFound();

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(bookLanguage);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BookLanguageExists(bookLanguage.LanguageId)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(bookLanguage);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var bookLanguage = await _context.BookLanguages
            .FirstOrDefaultAsync(m => m.LanguageId == id);
        if (bookLanguage == null) return NotFound();

        return View(bookLanguage);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var bookLanguage = await _context.BookLanguages.FindAsync(id);
        if (bookLanguage == null) return NotFound();

        _context.BookLanguages.Remove(bookLanguage);
        try
        {
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Usunięto język „{bookLanguage.LanguageName}”.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Nie można usunąć języka „{bookLanguage.LanguageName}” – jest przypisany do istniejących książek.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Index));
    }

    private bool BookLanguageExists(int id) => _context.BookLanguages.Any(e => e.LanguageId == id);
}
