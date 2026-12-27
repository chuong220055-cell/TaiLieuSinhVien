using System.Security.Claims;
using EduShareMvc.Data;
using EduShareMvc.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduShareMvc.Controllers;

public class AuthController : Controller
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthController(AppDbContext db) => _db = db;

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || _hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            ViewBag.Error = "Email hoặc mật khẩu không chính xác.";
            return View();
        }
        if (user.Status == "locked")
        {
            ViewBag.Error = "Tài khoản của bạn đã bị khóa.";
            return View();
        }

        await SignInUser(user);
        return RedirectToAction("Index", "Documents");
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        ViewBag.Faculties = await _db.Faculties.OrderBy(f => f.Name).ToListAsync();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string fullName, string studentCode, string email, int? facultyId, string password, string confirmPassword)
    {
        ViewBag.Faculties = await _db.Faculties.OrderBy(f => f.Name).ToListAsync();
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password != confirmPassword)
        {
            ViewBag.Error = "Mật khẩu tối thiểu 8 ký tự và phải trùng khớp.";
            return View();
        }
        if (await _db.Users.AnyAsync(u => u.Email == email || u.StudentCode == studentCode))
        {
            ViewBag.Error = "Email hoặc mã sinh viên đã tồn tại.";
            return View();
        }

        var user = new User
        {
            FullName = fullName,
            StudentCode = studentCode,
            Email = email,
            FacultyId = facultyId,
            Role = "student",
            Status = "active",
        };
        user.PasswordHash = _hasher.HashPassword(user, password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await SignInUser(user);
        return RedirectToAction("Index", "Documents");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Documents");
    }

    public IActionResult Denied() => View();

    private async Task SignInUser(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
