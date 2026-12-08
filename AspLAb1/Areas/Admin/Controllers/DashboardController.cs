using AspLAb1.Middleware;
using AspLAb1.Models;
using AspLAb1.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspLAb1.Areas.Admin.Controllers;

[Area("Admin")]
public class DashboardController : Controller
{
    private readonly RequestStats _stats;
    private readonly IBookService _books;
    private readonly PublisherReportRepository _publisherReport;

    public DashboardController(RequestStats stats, IBookService books, PublisherReportRepository publisherReport)
    {
        _stats = stats;
        _books = books;
        _publisherReport = publisherReport;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalRequests = _stats.Total;
        ViewBag.BooksCount = await _books.CountAsync();
        ViewBag.AuthorsCount = AuthorStoreMemory.Authors.Count;
        return View(_stats.TopPaths(5));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MergePublishers(int fromId, int toId)
    {
        try
        {
            int moved = await _publisherReport.MergePublishersAsync(fromId, toId);
            TempData["Success"] = $"Scalono wydawcę #{fromId} do #{toId}. Przeniesiono książek: {moved}.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Błąd podczas scalania wydawców: {ex.Message}";
        }

        return RedirectToAction(nameof(Index));
    }
}
