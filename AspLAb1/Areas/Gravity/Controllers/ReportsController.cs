using AspLAb1.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspLAb1.Areas.Gravity.Controllers;

[Area("Gravity")]
public class ReportsController : Controller
{
    private readonly PublisherReportRepository _repo;

    public ReportsController(PublisherReportRepository repo)
    {
        _repo = repo;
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
