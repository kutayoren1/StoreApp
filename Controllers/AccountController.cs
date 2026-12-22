using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.Services;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasherService _passwordHasher;

        public AccountController(AppDbContext context, IPasswordHasherService passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [HttpGet("account/login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Profile));
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost("account/login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var username = model.Username.Trim();
            var user = await _context.Users
                .FirstOrDefaultAsync(u => (u.Username == username || u.Email == username) && u.IsActive);

            if (user == null || !_passwordHasher.VerifyPassword(model.Password, user.PasswordHash, out var needsRehash))
            {
                ModelState.AddModelError("", "Kullanıcı adı/e-posta veya şifre hatalı.");
                return View(model);
            }

            if (needsRehash)
            {
                user.PasswordHash = _passwordHasher.HashPassword(model.Password);
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await SignInAsync(user, model.RememberMe);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return user.Role is "Admin" or "Editor"
                ? RedirectToAction("Index", "CmsDashboard")
                : RedirectToAction(nameof(Profile));
        }

        [HttpGet("account/register")]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Profile));
            }

            return View(new RegisterViewModel());
        }

        [HttpPost("account/register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var username = model.Username.Trim();
            var email = model.Email.Trim().ToLowerInvariant();

            if (await _context.Users.AnyAsync(u => u.Username == username))
            {
                ModelState.AddModelError(nameof(model.Username), "Bu kullanıcı adı zaten kullanılıyor.");
                return View(model);
            }

            if (await _context.Users.AnyAsync(u => u.Email != null && u.Email.ToLower() == email))
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi ile kayıtlı bir hesap zaten var.");
                return View(model);
            }

            var user = new User
            {
                Username = username,
                FullName = model.FullName.Trim(),
                Email = email,
                PasswordHash = _passwordHasher.HashPassword(model.Password),
                Role = "Customer",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            await SignInAsync(user, false);
            TempData["SuccessMessage"] = "Hoş geldiniz! Hesabınız başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Profile));
        }

        [Authorize]
        [HttpGet("account/profile")]
        public async Task<IActionResult> Profile()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(idClaim, out var userId))
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction(nameof(Login));
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .Where(o => o.UserId == userId || (!string.IsNullOrEmpty(user.Email) && o.CustomerEmail == user.Email))
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(new CustomerProfileViewModel
            {
                User = user,
                Orders = orders
            });
        }

        private async Task SignInAsync(User user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role),
                new("FullName", user.FullName ?? user.Username)
            };

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                claims.Add(new Claim(ClaimTypes.Email, user.Email));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties
                {
                    IsPersistent = rememberMe,
                    ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(4)
                });
        }
    }
}
