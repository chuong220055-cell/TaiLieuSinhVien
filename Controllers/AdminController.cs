using EduShareMvc.Data;
using EduShareMvc.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduShareMvc.Controllers;

[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? month, int? year)
    {
        var m = month ?? DateTime.Now.Month;
        var y = year ?? DateTime.Now.Year;

        ViewBag.UsersCount = await _db.Users.CountAsync();
        ViewBag.DocsCount = await _db.Documents.CountAsync();
        ViewBag.PendingCount = await _db.Documents.CountAsync(d => d.Status == "pending");
        ViewBag.TotalDownloads = await _db.Documents.SumAsync(d => (int?)d.Downloads) ?? 0;
        ViewBag.Month = m;
        ViewBag.Year = y;

        var topMonthly = await _db.DownloadLogs
            .Include(l => l.Document)!.ThenInclude(d => d!.Subject)
            .Where(l => l.DownloadedAt.Year == y && l.DownloadedAt.Month == m)
            .GroupBy(l => new { l.DocumentId, l.Document!.Title, SubjectName = l.Document.Subject!.Name })
            .Select(g => new { g.Key.Title, g.Key.SubjectName, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToListAsync();

        ViewBag.TopMonthly = topMonthly;
        return View();
    }

    public async Task<IActionResult> Documents(string status = "pending")
    {
        var docs = await _db.Documents
            .Include(d => d.Subject)
            .Include(d => d.User)
            .Where(d => d.Status == status)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        ViewBag.Status = status;
        return View(docs);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc != null) { doc.Status = "approved"; doc.RejectReason = null; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Documents), new { status = "pending" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide(int id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc != null) { doc.Status = "hidden"; doc.RejectReason = "Vi phạm quy định."; await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Documents), new { status = "approved" });
    }

    public async Task<IActionResult> Users() => View(await _db.Users.Include(u => u.Faculty).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(int id)
    {
        var u = await _db.Users.FindAsync(id);
        if (u != null && u.Email != User.Identity?.Name)
        {
            u.Status = u.Status == "active" ? "locked" : "active";
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Faculties() => View(await _db.Faculties.Include(f => f.Subjects).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddFaculty(string code, string name)
    {
        if (!string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(name))
        {
            _db.Faculties.Add(new Faculty { Code = code.Trim(), Name = name.Trim() });
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Faculties));
    }
}
