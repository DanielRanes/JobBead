using System.Security.Claims;
using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobSiteBEAD.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminFunctionController : Controller
    {
        private readonly BeadJobsDB _context;
        private readonly IJobService _service;

        public AdminFunctionController(BeadJobsDB context, IJobService service)
        {
            _context = context;
            _service = service;
        }

        #region CategoryCRUD
        [HttpPost]
        public IActionResult AddCategory(int id, string categoryName)
        {
            string errorMessage = string.Empty;
            string successMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(categoryName))
            {
                errorMessage = "A kategória neve nem lehet üres!";
            }
            else if (_context.Categories.Any(c => c.Name == categoryName))
            {
                errorMessage = "Már létezik ilyen nevű kategória!";
            }
            else
            {
                _context.Categories.Add(new Category { Name = categoryName });
                _context.SaveChanges();
                successMessage = "Kategória sikeresen hozzáadva!";
            }

            SetCategoryMessage(errorMessage, successMessage);
            return RedirectToAction("AdminCategories", "AdminNav", new { id = id });
        }

        [HttpPost]
        public IActionResult UpdateCategory(int id, int categoryId, string newCategoryName)
        {
            string errorMessage = string.Empty;
            string successMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(newCategoryName))
            {
                errorMessage = "A módosított név nem lehet üres!";
            }
            else
            {
                Category? category = _context.Categories.FirstOrDefault(c => c.Id == categoryId);
                if (category == null)
                {
                    errorMessage = "A módosítandó kategória nem található!";
                }
                else if (_context.Categories.Any(c => c.Name == newCategoryName && c.Id != categoryId))
                {
                    errorMessage = "Már létezik ilyen nevű másik kategória!";
                }
                else
                {
                    try
                    {
                        category.Name = newCategoryName.Trim();
                        _context.SaveChanges();
                        successMessage = "Kategória sikeresen módosítva!";
                    }
                    catch (DbUpdateException)
                    {
                        errorMessage = "Hiba történt a kategória módosítása során az adatbázisban!";
                    }
                }
            }

            SetCategoryMessage(errorMessage, successMessage);
            return RedirectToAction("AdminCategories", "AdminNav", new { id = id });
        }

        [HttpPost]
        public IActionResult DeleteCategory(int id, int categoryId)
        {
            string errorMessage = string.Empty;
            string successMessage = string.Empty;

            Category? category = _context.Categories.FirstOrDefault(c => c.Id == categoryId);
            if (category == null)
            {
                errorMessage = "A törlendő kategória nem található!";
            }
            else if (_context.Jobs.Any(j => j.Category == categoryId))
            {
                errorMessage = "A kategória nem törölhető, mert már tartozik hozzá álláshirdetés!";
            }
            else
            {
                try
                {
                    _context.Categories.Remove(category);
                    _context.SaveChanges();
                    successMessage = "Kategória sikeresen törölve!";
                }
                catch (DbUpdateException)
                {
                    errorMessage = "Hiba történt a kategória törlése során az adatbázisban!";
                }
            }

            SetCategoryMessage(errorMessage, successMessage);
            return RedirectToAction("AdminCategories", "AdminNav", new { id = id });
        }

        private void SetCategoryMessage(string errorMessage, string successMessage)
        {
            if (!string.IsNullOrEmpty(errorMessage))
            {
                TempData["ErrorMessage"] = errorMessage;
            }

            if (!string.IsNullOrEmpty(successMessage))
            {
                TempData["SuccessMessage"] = successMessage;
            }
        }
        #endregion

        #region JobCRUD
        [HttpPost]
        public async Task<IActionResult> AddJob(int id, DateOnly date, DateOnly dueDate, int category, string positionName, string workDesc, string companyDesc, string expectations, string benefs, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(positionName))
            {
                TempData["ErrorMessage"] = "A pozíció neve nem lehet üres!";
                return RedirectToAction("AdminNewJobs", "AdminNav", new { id = id });
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            if (date < today.AddMonths(-1) || dueDate < today)
            {
                isActive = false;
            }

            Job newJob = new Job
            {
                Date = date,
                DueDate = dueDate,
                Category = category,
                PositionName = positionName,
                WorkDesc = workDesc,
                CompanyDesc = companyDesc,
                Expectations = expectations,
                Benefs = benefs,
                IsActive = isActive
            };

            await _service.AddJobAsync(newJob);

            TempData["SuccessMessage"] = "Az új állás sikeresen rögzítve!";
            return RedirectToAction("AdminNewJobs", "AdminNav", new { id = id });
        }
        
        [HttpPost]
        public async Task<IActionResult> UpdateJob(int adminId, int jobId, DateOnly date, DateOnly dueDate, int category, string positionName, string workDesc, string companyDesc, string expectations, string benefs, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(positionName))
            {
                TempData["ErrorMessage"] = "A pozíció neve nem lehet üres!";
                return RedirectToAction("ModifyJobs", "AdminNav", new { id = adminId, jobId = jobId });
            }

            Job? job = await _service.GetJobByIdAsync(jobId);
            if (job == null)
            {
                TempData["ErrorMessage"] = "A módosítandó állás nem található!";
                return RedirectToAction("AdminMain", "AdminNav", new { id = adminId });
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            DateOnly editCutoff = today.AddDays(7);

            if (_service.IsJobExpiredByDate(job) && job.IsActive)
            {
                job.IsActive = false;
                await _service.UpdateJobAsync(job);
            }

            if (job.DueDate <= editCutoff)
            {
                TempData["ErrorMessage"] = "Ez az álláshirdetés a lejárat előtti 7 napon belül (vagy már lejártként) nem szerkeszthető!";
                return RedirectToAction("AdminMain", "AdminNav", new { id = adminId });
            }

            job.Date = date;
            job.DueDate = dueDate;
            job.Category = category;
            job.PositionName = positionName;
            job.WorkDesc = workDesc;
            job.CompanyDesc = companyDesc;
            job.Expectations = expectations;
            job.Benefs = benefs;
            job.IsActive = isActive;

            await _service.UpdateJobAsync(job);

            TempData["SuccessMessage"] = "Az állás adatai és a határidő sikeresen frissítve!";
            return RedirectToAction("ModifyJobs", "AdminNav", new { id = adminId, jobId = jobId });
        }
        
        [HttpPost]
        public async Task<IActionResult> DeleteJob(int adminId, int jobId)
        {
            Job? job = await _service.GetJobByIdAsync(jobId);
            if (job != null)
            {
                await _service.DeleteJobAsync(jobId);
                TempData["SuccessMessage"] = "Az állás sikeresen törölve!";
            }
            else
            {
                TempData["ErrorMessage"] = "A törlendő állás nem található!";
            }

            return RedirectToAction("AdminMain", "AdminNav", new { id = adminId });
        }
        #endregion

        #region UpdateUser
        [HttpPost]
        public async Task<IActionResult> UpdateUser(int adminId, int userId, string userName, string rank)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                TempData["ErrorMessage"] = "A felhasználónév nem lehet üres!";
                return RedirectToAction("ModifyUser", "AdminNav", new { adminId = adminId, userId = userId });
            }

            User? userToUpdate = await _context.Users
                .Include(u => u.Cv)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (userToUpdate == null)
            {
                TempData["ErrorMessage"] = "A felhasználó nem található!";
                return RedirectToAction("AllUsers", "AdminNav", new { id = adminId });
            }

            if (await _context.Users.AnyAsync(u => u.UserName == userName && u.Id != userId))
            {
                TempData["ErrorMessage"] = "Ez a felhasználónév már foglalt!";
                return RedirectToAction("ModifyUser", "AdminNav", new { adminId = adminId, userId = userId });
            }

            if (userToUpdate.Rank != "Admin" && rank == "Admin" && userToUpdate.CvId != null)
            {
                List<JobApplic> applics = await _context.JobApplics
                    .Where(ja => ja.CvId == userToUpdate.CvId.Value)
                    .ToListAsync();

                if (applics.Any())
                {
                    _context.JobApplics.RemoveRange(applics);
                }
            }

            userToUpdate.UserName = userName;
            userToUpdate.Rank = rank;

            _context.Users.Update(userToUpdate);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "A felhasználó adatai sikeresen frissítve!";
            return RedirectToAction("ModifyUser", "AdminNav", new { adminId = adminId, userId = userId });
        }
        #endregion

        #region DeleteUser & DeleteOwnAdminAccount
        [HttpPost]
        public async Task<IActionResult> DeleteUser(int adminId, int userId)
        {
            User? userToDelete = await GetUserWithFavsAsync(userId);
            if (userToDelete != null)
            {
                await DeleteUserInternalAsync(userToDelete);
                TempData["SuccessMessage"] = "A felhasználó sikeresen törölve!";
            }
            else
            {
                TempData["ErrorMessage"] = "A törlendő felhasználó nem található!";
            }

            return RedirectToAction("AllUsers", "AdminNav", new { id = adminId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteOwnAdminAccount(int adminId)
        {
            string? claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimValue, out int currentUserId) || currentUserId != adminId)
            {
                return Forbid();
            }

            bool hasOtherAdmin = await _context.Users.AnyAsync(u => u.Rank == "Admin" && u.Id != adminId);
            if (!hasOtherAdmin)
            {
                TempData["ErrorMessage"] = "Nem lehetséges a fiók törlése, mert Ő maga az egyetlen admin!";
                return RedirectToAction("AllUsers", "AdminNav", new { id = adminId });
            }

            User? adminToDelete = await GetUserWithFavsAsync(adminId);
            if (adminToDelete == null)
            {
                TempData["ErrorMessage"] = "A felhasználó nem található!";
                return RedirectToAction("Login", "LoginC");
            }

            await DeleteUserInternalAsync(adminToDelete);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["SuccessMessage"] = "Az admin fiókod sikeresen törölve lett.";
            return RedirectToAction("Login", "LoginC");
        }

        private async Task<User?> GetUserWithFavsAsync(int userId)
        {
            return await _context.Users
                .Include(u => u.Favs)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        private async Task DeleteUserInternalAsync(User userToDelete)
        {
            if (userToDelete.Favs.Any())
            {
                _context.Favs.RemoveRange(userToDelete.Favs);
            }

            if (userToDelete.CvId != null)
            {
                List<JobApplic> applics = await _context.JobApplics
                    .Where(ja => ja.CvId == userToDelete.CvId.Value)
                    .ToListAsync();

                if (applics.Any())
                {
                    _context.JobApplics.RemoveRange(applics);
                }

                Cv? cv = await _context.Cvs.FirstOrDefaultAsync(c => c.Id == userToDelete.CvId.Value);
                if (cv != null)
                {
                    _context.Cvs.Remove(cv);
                }
            }

            _context.Users.Remove(userToDelete);
            await _context.SaveChangesAsync();
        }
        #endregion

        #region UpdateApplicationStatus
        [HttpPost]
        public async Task<IActionResult> UpdateApplicationStatus(int adminId, int aplicId, int status)
        {
            JobApplic? application = await _context.JobApplics.FirstOrDefaultAsync(ja => ja.Id == aplicId);
            if (application != null)
            {
                application.Status = status; // 2 = Elfogadva, 3 = Elutasítva
                application.Notice = 2; // 2 = Admin által frissítve
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "A jelentkezés státusza sikeresen frissítve!";
            }
            else
            {
                TempData["ErrorMessage"] = "A jelentkezés nem található!";
            }

            return RedirectToAction("OverviewAplic", "AdminNav", new { adminId = adminId, aplicId = aplicId });
        }
        #endregion
    }
}