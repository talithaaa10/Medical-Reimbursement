using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Resources;
using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Security.Claims;

namespace MedicalReimbursement.Controllers
{
    [Authorize]
    public class AccessController : Controller
    {
        private readonly UserService userService;
        private readonly AuthSettings authSettings;

        public AccessController(UserService userService, IOptions<AuthSettings> authSettings)
        {
            this.userService = userService;
            this.authSettings = authSettings.Value;
        }

        public IActionResult Index()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToLocal(returnUrl);

            ViewBag.UserName = "";
            ViewBag.Password = "";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password, string returnUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    return Ok(new { status = "error", mesage = "Username or password cannot be empty", returnUrl });
                }

                UserResource userRes = null;

                // 1. Cek Admin konfigurasi
                bool isAdmin = authSettings != null
                    && string.Equals(username.Trim(), authSettings.Username, StringComparison.OrdinalIgnoreCase)
                    && password == authSettings.Password;

                if (isAdmin)
                {
                    userRes = new UserResource
                    {
                        Id = AuthConfig.ConfigAdminId,
                        UserName = authSettings.Username,
                        Name = authSettings.Name,
                        Role = "Administrator",
                        IsAdministrator = true
                    };
                }
                else
                {
                    // 2. Cek database / AD via userService
                    userRes = userService.Login(username, password);
                }

                if (userRes == null)
                {
                    return Ok(new { status = "error", mesage = "Invalid username or password", returnUrl });
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, userRes.UserName),
                    new Claim("UserId", userRes.Id.ToString()),
                    new Claim("SessionId", Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.UserData, JsonConvert.SerializeObject(userRes))
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                return Ok(new
                {
                    status = "success",
                    mesage = "Login success",
                    returnUrl = returnUrl
                });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    status = "error",
                    mesage = ex.GetBaseException().Message,
                    returnUrl = returnUrl
                });
            }
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }
    }
}
