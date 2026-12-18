using Microsoft.AspNetCore.Mvc;
using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Models.Login;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Linq;

namespace JobSiteBEAD.Controllers
{
    public class RegistC : Controller
    {
        private readonly BeadJobsDB _context;

        public RegistC(BeadJobsDB context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Regist()
        {
            return View("~/Views/Home/Regist.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> Regist(RegistModel model)
        {
            bool exists = !string.IsNullOrEmpty(model.UserName) &&
                          _context.Users.Any(u => u.UserName == model.UserName);

            string? errorMessage = CheckRegist(model, exists);
            if (errorMessage != null)
            {
                ViewBag.Error = errorMessage;
                return View("~/Views/Home/Regist.cshtml", model);
            }

            User newUser = new User();
            newUser.UserName = model.UserName;

            PasswordHasher<User> hasher = new PasswordHasher<User>();
            newUser.Pw = hasher.HashPassword(newUser, model.Password);

            newUser.Rank = "User";
            newUser.CvId = null;

            _context.Users.Add(newUser);
            _context.SaveChanges();

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, newUser.Id.ToString()),
                new Claim(ClaimTypes.Name, newUser.UserName),
                new Claim(ClaimTypes.Role, newUser.Rank)
            };

            ClaimsIdentity claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

            return RedirectToAction("Login", "LoginC");
        }

        public static string? CheckRegist(RegistModel model, bool userNameExists)
        {
            if (string.IsNullOrEmpty(model.UserName) || model.UserName.Length < 6)
            {
                return "A felhasználónévnek legalább 6 karakternek kell lennie!";
            }

            foreach (char c in model.UserName)
            {
                if (!char.IsLetter(c))
                {
                    return "A felhasználónév csak betűket tartalmazhat!";
                }
            }

            if (userNameExists)
            {
                return "Ez a felhasználónév már foglalt!";
            }

            if (string.IsNullOrEmpty(model.Password) || model.Password.Length < 8 || model.Password.Length > 20)
            {
                return "A jelszónak 8 és 20 karakter között kell lennie!";
            }

            if (model.Password != model.PasswordAgain)
            {
                return "A két jelszó nem egyezik!";
            }

            return null;
        }
    }
}