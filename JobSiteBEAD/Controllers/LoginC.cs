using JobSiteBEAD.Models;
using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Models.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace JobSiteBEAD.Controllers
{
    public class LoginC : Controller
    {
        private readonly BeadJobsDB _context;

        public LoginC(BeadJobsDB context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View("~/Views/Home/Login.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model)
        {
            if (string.IsNullOrEmpty(model.UserName) || string.IsNullOrEmpty(model.Password))
            {
                ViewBag.Error = "Minden mezőt ki kell tölteni!";
                return View("~/Views/Home/Login.cshtml", model);
            }

            var user = _context.Users.FirstOrDefault(u => u.UserName == model.UserName);
            if (user == null)
            {
                ViewBag.Error = "Hibás felhasználónév vagy jelszó!";
                return View("~/Views/Home/Login.cshtml", model);
            }

            var hasher = new PasswordHasher<User>();
            var result = hasher.VerifyHashedPassword(user, user.Pw, model.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Hibás felhasználónév vagy jelszó!";
                return View("~/Views/Home/Login.cshtml", model);
            }

            
            var claims = new List<Claim> // létrehozunk egy claim listát (beépített a claim)
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // a felhasználó azonosítója (Id) a claimben
                new Claim(ClaimTypes.Name, user.UserName), // a felhasználó neve
                new Claim(ClaimTypes.Role, user.Rank) // a felhasználó rangja (Admin vagy User)
            };

            ClaimsIdentity claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme); // létrehozzuk a ClaimsIdentity-t a claim-ekből és a cookie autentikációs sémából
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity)); // bejelentkeztetjük a felhasználót, és kiírjuk a cookie-t a válaszba

            // Átirányítás a felhasználó Rank értéke alapján a megfelelő navigációs kontrollerbe
            if (user.Rank == "Admin")
            {
                return RedirectToAction("AdminMain", "AdminNav", new { id = user.Id });
            }
            else
            {
                return RedirectToAction("UserMain", "UserNav", new { id = user.Id });
            }
        }
    }
}