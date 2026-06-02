using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Queuing.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Queuing.Controllers
{
    public class AccountController : Controller
    {
        private readonly QueuingDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AccountController(QueuingDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                // If already logged in, redirect to returnUrl or home
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Terminal");
            }

            // Store returnUrl in ViewData for the view
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            // Keep returnUrl in ViewData in case validation fails
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == model.Username);

            if (user == null || !VerifyPassword(model.Password, user.Password))
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("FullName", $"{user.Firstname} {user.Lastname}".Trim()),
                new Claim("UserLevel", (user.UserLevel ?? 2).ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(30) : DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            // Store login time in session
            HttpContext.Session.SetString("LoginTime", DateTime.UtcNow.ToString());
            HttpContext.Session.SetString("UserId", user.Id.ToString());

            // Always redirect to the page user tried to access
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // Only go to home if no return URL specified
            return RedirectToAction("Index", "Terminal");
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            // Clear all session data
            HttpContext.Session.Clear();

            // Sign out from authentication
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // Clear cache to prevent back button access
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            return RedirectToAction("Login", "Account");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout(string? returnUrl = null)
        {
            // Clear all session data
            HttpContext.Session.Clear();

            // Sign out from authentication
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // Clear cache to prevent back button access
            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            return RedirectToAction("Login", "Account");
        }

        // DEBUG HELPER - Create test admin user
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> CreateTestUser()
        {
            try
            {
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == "admin");
                if (existingUser != null)
                {
                    return Content($"Admin user already exists. Username: admin, Try password: 123");
                }

                var user = new User
                {
                    Username = "admin",
                    Password = HashPassword("123"),
                    Firstname = "System",
                    Lastname = "Administrator"
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return Content($"✓ Admin user created successfully!\n\nUsername: admin\nPassword: 123\n\nYou can now login at /Account/Login");
            }
            catch (Exception ex)
            {
                return Content($"Error creating user: {ex.Message}\n\nStack: {ex.StackTrace}");
            }
        }

        // DEBUG HELPER - Test login
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> TestLogin(string username = "admin", string password = "123")
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            
            if (user == null)
            {
                return Content($"❌ User '{username}' not found. Visit /Account/CreateTestUser to create it.");
            }

            var isValid = VerifyPassword(password, user.Password);
            
            var result = new StringBuilder();
            result.AppendLine($"=== LOGIN TEST ===\n");
            result.AppendLine($"Username: {username}");
            result.AppendLine($"Password Entered: {password}");
            result.AppendLine($"User Found: ✓");
            result.AppendLine($"Stored Password Format: {(user.Password.Contains(':') ? "HASHED" : "PLAIN TEXT")}");
            result.AppendLine($"Password Verification: {(isValid ? "✓ SUCCESS" : "❌ FAILED")}");

            return Content(result.ToString());
        }

        [HttpGet]
        public IActionResult HashExistingPasswords()
        {
            if (!_env.IsDevelopment())
            {
                return NotFound();
            }

            var users = _context.Users.ToList();
            var count = 0;
            foreach (var user in users)
            {
                if (!user.Password.Contains(':'))
                {
                    user.Password = HashPassword(user.Password);
                    count++;
                }
            }
            _context.SaveChanges();
            return Content($"Hashed {count} password(s) successfully");
        }

        private bool VerifyPassword(string enteredPassword, string storedPassword)
        {
            if (storedPassword.Contains(':'))
            {
                return VerifyHashedPassword(enteredPassword, storedPassword);
            }
            
            return enteredPassword == storedPassword;
        }

        private bool VerifyHashedPassword(string password, string hashedPassword)
        {
            try
            {
                var parts = hashedPassword.Split(':');
                if (parts.Length != 2) return false;

                var salt = Convert.FromBase64String(parts[0]);
                var hash = Convert.FromBase64String(parts[1]);

                using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000, HashAlgorithmName.SHA256);
                var computedHash = pbkdf2.GetBytes(32);

                return CryptographicOperations.FixedTimeEquals(hash, computedHash);
            }
            catch
            {
                return false;
            }
        }

        private string HashPassword(string password)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[16];
            rng.GetBytes(salt);

            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(32);

            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }
    }
}