using System.Security.Claims;
using EduShareMvc.Data;
using EduShareMvc.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduShareMvc.Controllers;

public class DocumentsController : Controller
{
    private readonly AppDbContext _db;
    private readonly string _uploadDir;
    private static readonly string[] AllowedExts = { "pdf", "docx", "pptx" };

    public DocumentsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _uploadDir = Path.Combine(env.ContentRootPath, "App_Data", "Uploads");
        Directory.CreateDirectory(_uploadDir);
    }

    public async Task<IActionResult> Index(string? q, int? facultyId, int? subjectId, string sort = "latest")
    {
        var query = _db.Documents
            .Include(d => d.Subject)!.ThenInclude(s => s!.Faculty)
            .Include(d => d.Ratings)
            .Where(d => d.Status == "approved");

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(d => d.Title.Contains(q.Trim()));
        if (facultyId.HasValue)
            query = query.Where(d => d.Subject!.FacultyId == facultyId.Value);
        if (subjectId.HasValue)
            query = query.Where(d => d.SubjectId == subjectId.Value);

        // Whitelist cột sắp xếp để phòng chống SQL Injection
        query = sort switch
        {
            "downloads" => query.OrderByDescending(d => d.Downloads),
            "rating" => query.OrderByDescending(d => d.Ratings.Any() ? d.Ratings.Average(r => r.Stars) : 0),
            _ => query.OrderByDescending(d => d.CreatedAt),
        };

        ViewBag.Faculties = await _db.Faculties.OrderBy(f => f.Name).ToListAsync();
        ViewBag.Subjects = await _db.Subjects.OrderBy(s => s.Name).ToListAsync();
        ViewBag.Sort = sort;
        ViewBag.Q = q;
        ViewBag.FacultyId = facultyId;
        ViewBag.SubjectId = subjectId;

        return View(await query.ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var doc = await _db.Documents
            .Include(d => d.Subject)!.ThenInclude(s => s!.Faculty)
            .Include(d => d.User)
            .Include(d => d.Comments.Where(c => c.Status == "visible")).ThenInclude(c => c.User)
            .Include(d => d.Ratings)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doc == null) return NotFound();

        ViewBag.Related = await _db.Documents
            .Include(d => d.Subject)
            .Where(d => d.Status == "approved" && d.Id != id &&
                        (d.SubjectId == doc.SubjectId || d.Subject!.FacultyId == doc.Subject!.FacultyId))
            .OrderByDescending(d => d.SubjectId == doc.SubjectId)
            .ThenByDescending(d => d.Downloads)
            .Take(4)
            .ToListAsync();

        return View(doc);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Upload()
    {
        ViewBag.Subjects = await _db.Subjects.Include(s => s.Faculty).OrderBy(s => s.Name).ToListAsync();
        return View();
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Upload(string title, int subjectId, string? description, IFormFile? file)
    {
        ViewBag.Subjects = await _db.Subjects.Include(s => s.Faculty).OrderBy(s => s.Name).ToListAsync();
        if (file == null || file.Length == 0 || file.Length > 10 * 1024 * 1024)
        {
            ViewBag.Error = "Vui lòng chọn tệp hợp lệ (tối đa 10 MB).";
            return View();
        }

        var ext = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant();
        if (!AllowedExts.Contains(ext))
        {
            ViewBag.Error = "Chỉ chấp nhận tệp PDF, DOCX hoặc PPTX.";
            return View();
        }

        var safeName = $"{Guid.NewGuid():N}.{ext}";
        var fullPath = Path.Combine(_uploadDir, safeName);
        using (var fs = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(fs);
        }

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _db.Documents.Add(new Document
        {
            UserId = userId,
            SubjectId = subjectId,
            Title = title.Trim(),
            Description = description?.Trim(),
            OriginalName = Path.GetFileName(file.FileName),
            StoredPath = safeName,
            FileExt = ext,
            MimeType = file.ContentType,
            FileSize = file.Length,
            Status = User.IsInRole("admin") ? "approved" : "pending",
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Tải lên thành công! Tài liệu đang chờ quản trị viên duyệt.";
        return RedirectToAction(nameof(Mine));
    }

    [Authorize]
    public async Task<IActionResult> Mine()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var docs = await _db.Documents.Include(d => d.Subject)
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        return View(docs);
    }

    public async Task<IActionResult> Download(int id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc == null) return NotFound();

        var fullPath = Path.Combine(_uploadDir, doc.StoredPath);
        if (!System.IO.File.Exists(fullPath))
            return NotFound("Không tìm thấy tệp vật lý trên máy chủ.");

        doc.Downloads += 1;
        int? userId = User.Identity?.IsAuthenticated == true
            ? int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)
            : null;
        _db.DownloadLogs.Add(new DownloadLog { DocumentId = doc.Id, UserId = userId });
        await _db.SaveChangesAsync();

        return PhysicalFile(fullPath, doc.MimeType, doc.OriginalName);
    }

    public async Task<IActionResult> Preview(int id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc == null || doc.FileExt != "pdf") return BadRequest("Chỉ xem trước tệp PDF.");
        var fullPath = Path.Combine(_uploadDir, doc.StoredPath);
        if (!System.IO.File.Exists(fullPath)) return NotFound();
        return PhysicalFile(fullPath, "application/pdf");
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int id, string content)
    {
        if (!string.IsNullOrWhiteSpace(content))
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            _db.Comments.Add(new Comment { DocumentId = id, UserId = userId, Content = content.Trim() });
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Rate(int id, byte stars)
    {
        if (stars is >= 1 and <= 5)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var existing = await _db.Ratings.FirstOrDefaultAsync(r => r.DocumentId == id && r.UserId == userId);
            if (existing == null)
                _db.Ratings.Add(new Rating { DocumentId = id, UserId = userId, Stars = stars });
            else
                existing.Stars = stars;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
