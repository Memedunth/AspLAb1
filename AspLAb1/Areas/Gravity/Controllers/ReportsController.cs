using AspLAb1.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspLAb1.Areas.Gravity.Controllers;

[Area("Gravity")]
public class ReportsController : Controller
{
    private readonly PublisherReportRepository _repo;
    private readonly LoadingBenchmarkService _benchmark;

    public ReportsController(PublisherReportRepository repo, LoadingBenchmarkService benchmark)
    {
        _repo = repo;
        _benchmark = benchmark;
    }

    public async Task<IActionResult> LoadingBenchmark(int bookId = 1)
    {
        var report = await _benchmark.RunAsync(bookId);
        if (report == null) return NotFound();
        return View(report);
    }

    public async Task<IActionResult> Index(string? search = null, int top = 20)
    {
        top = Math.Clamp(top, 1, 500);
        var stats = await _repo.GetStatsAsync(search, top);
        ViewBag.Search = search;
        ViewBag.Top = top;
        return View(stats);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MergePublishers(int fromId, int toId, string? search = null, int top = 20)
    {
        try
        {
            int moved = await _repo.MergePublishersAsync(fromId, toId);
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

        return RedirectToAction(nameof(Index), new { search, top });
    }
}
