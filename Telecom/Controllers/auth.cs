using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Telecom.Models;

namespace Telecom.Controllers
{
    public class AuthController : Controller
    {
        private readonly NexusDbContext _db;

        public AuthController(NexusDbContext db)
        {
            _db = db;
        }

        #region Default Login

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // Default to Staff Login for back-office, or Customer Login if returnUrl points to User
            if (!string.IsNullOrEmpty(returnUrl) && returnUrl.Contains("/User/", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("CustomerLogin", new { returnUrl });
            }
            return RedirectToAction("StaffLogin", new { returnUrl });
        }

        #endregion

        #region Separate Customer Login

        [HttpGet]
        public IActionResult CustomerLogin(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CustomerLogin(string username, string password, string? returnUrl = null)
        {
            var user = await _db.Users
                .Include(u => u.Role)
                .Include(u => u.Customer)
                .FirstOrDefaultAsync(u => u.Username == username && u.PasswordHash == password && (u.IsActive ?? true));

            if (user != null)
            {
                var roleName = user.Role?.RoleName ?? "Customer";
                var displayName = user.Customer != null ? $"{user.Customer.FirstName} {user.Customer.LastName}" : user.Username;

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Role, roleName),
                    new Claim("DisplayName", displayName)
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                Response.Cookies.Append("NexusUserID", user.UserId.ToString(), new Microsoft.AspNetCore.Http.CookieOptions
                {
                    Expires = DateTimeOffset.Now.AddDays(30),
                    HttpOnly = true
                });

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                if (!roleName.Equals("Customer", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Index", "Home");
                }

                return RedirectToAction("Dashboard", "User");
            }

            ViewBag.Error = "Invalid subscriber username or password. Please check your credentials.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        #endregion

        #region Separate Staff / Employee Login

        [HttpGet]
        public IActionResult StaffLogin(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffLogin(string username, string password, string? returnUrl = null)
        {
            var user = await _db.Users
                .Include(u => u.Role)
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.Username == username && u.PasswordHash == password && (u.IsActive ?? true));

            if (user != null)
            {
                var roleName = user.Role?.RoleName ?? "Employee";

                // Ensure customer cannot log into employee backend through staff portal
                if (roleName.Equals("Customer", StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.Error = "This portal is reserved for employee and administrative staff. Customers please log in via the Customer Portal.";
                    ViewBag.ReturnUrl = returnUrl;
                    return View();
                }

                var displayName = user.Employee != null ? $"{user.Employee.FirstName} {user.Employee.LastName}" : user.Username;

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Role, roleName),
                    new Claim("DisplayName", displayName)
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                Response.Cookies.Append("NexusUserID", user.UserId.ToString(), new Microsoft.AspNetCore.Http.CookieOptions
                {
                    Expires = DateTimeOffset.Now.AddDays(30),
                    HttpOnly = true
                });

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Invalid staff credentials or unauthorized employee account.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        #endregion

        #region Customer Registration

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string username,
            string password,
            string firstName,
            string lastName,
            string cnicOrPassport,
            string email,
            string phone,
            string address,
            string cityCode)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Username and password are required.";
                return View();
            }

            if (await _db.Users.AnyAsync(u => u.Username == username))
            {
                ViewBag.Error = "Username is already taken. Please choose another one.";
                return View();
            }

            var customerRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == "Customer");
            if (customerRole == null)
            {
                customerRole = new Role { RoleName = "Customer" };
                _db.Roles.Add(customerRole);
                await _db.SaveChangesAsync();
            }

            var newUser = new User
            {
                Username = username.Trim(),
                PasswordHash = password,
                RoleId = customerRole.RoleId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _db.Users.Add(newUser);
            await _db.SaveChangesAsync();

            var newCustomer = new Customer
            {
                UserId = newUser.UserId,
                FirstName = firstName?.Trim() ?? "",
                LastName = lastName?.Trim() ?? "",
                CnicOrPassport = cnicOrPassport?.Trim() ?? "",
                Email = email?.Trim() ?? "",
                Phone = phone?.Trim() ?? "",
                Address = address?.Trim() ?? "",
                CityCode = string.IsNullOrWhiteSpace(cityCode) ? "001" : cityCode.Trim(),
                ProofDocumentPath = null
            };

            _db.Customers.Add(newCustomer);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Customer account registered successfully! Please log in to your portal.";
            return RedirectToAction("CustomerLogin");
        }

        #endregion

        #region Logout & Access Denied

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            Response.Cookies.Delete("NexusUserID");
            return RedirectToAction("Index", "User");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        #endregion
    }
}