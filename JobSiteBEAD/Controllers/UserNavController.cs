using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScottPlot;
using System.Linq;
using System.Security.Claims;

namespace JobSiteBEAD.Controllers
{
    [Authorize] // Csak bejelentkezett felhasználók férhetnek hozzá az UserNavController-hez
    public class UserNavController : Controller
    {
        private readonly BeadJobsDB _DBcontext;
        private readonly IJobService _service;

        public UserNavController(BeadJobsDB DBcontext, IJobService Service)
        {
            _DBcontext = DBcontext;
            _service = Service;
        }

        #region CheckAuthorization
        private bool TryGetCurrentUserId(out int userId)
        {
            userId = 0;
            string? claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claimValue, out userId); // Ellenőrizzük, hogy a bejelentkezett felhasználó azonosítója érvényes szám-e
        }

        private bool IsSameOrAdmin(int targetUserId)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            return TryGetCurrentUserId(out int currentUserId) && currentUserId == targetUserId;
        }
        #endregion

        #region UserMain
        [HttpGet]
        public async Task<IActionResult> UserMain(int id, int? categoryId = null, string? searchKeyword = null)
        {
            if (!IsSameOrAdmin(id))
            {
                return Forbid(); // Ha a bejelentkezett felhasználó nem admin és nem a saját azonosítójával próbál hozzáférni, akkor megtagadjuk a hozzáférést
            }

            User? user = _DBcontext.Users.FirstOrDefault(u => u.Id == id);
            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            List<Category> categoriesList = _DBcontext.Categories.ToList();
            List<Job> allActiveJobs = await _service.GetActiveJobsAsync();

            var categoryStats = categoriesList.Select(c => new
            {
                CategoryName = c.Name,
                JobCount = allActiveJobs.Count(j => j.Category == c.Id)
            }).ToList();

            ScottPlot.Plot piePlot = new();
            List<ScottPlot.PieSlice> slices = new();
            ScottPlot.Palettes.Category10 palette = new();

            for (int i = 0; i < categoryStats.Count; i++)
            {
                var stat = categoryStats[i];
                if (stat.JobCount > 0)
                {
                    slices.Add(new ScottPlot.PieSlice
                    {
                        Value = stat.JobCount,
                        FillColor = palette.GetColor(i),
                        Label = stat.JobCount.ToString(),
                        LegendText = $"{stat.CategoryName} ({stat.JobCount})"
                    });
                }
            }

            if (slices.Count > 0)
            {
                var pie = piePlot.Add.Pie(slices);
                pie.ExplodeFraction = 0.05;
                pie.SliceLabelDistance = 0.5;
                piePlot.Axes.Frameless();
                piePlot.HideGrid();
                piePlot.ShowLegend();

                byte[] piePng = piePlot.GetImageBytes(500, 380, ScottPlot.ImageFormat.Png);
                ViewBag.PieChartBase64 = $"data:image/png;base64,{Convert.ToBase64String(piePng)}";
            }
            else
            {
                ViewBag.PieChartBase64 = null;
            }

            IEnumerable<Job> filteredJobs = allActiveJobs;

            if (categoryId.HasValue)
            {
                filteredJobs = filteredJobs.Where(j => j.Category == categoryId.Value);
            }

            string searchedWord = (searchKeyword ?? string.Empty).Trim().ToLower();
            if (!string.IsNullOrEmpty(searchedWord))
            {
                // végignézi az egyes munkákhoz hogy szerepel-e a keresett szó a megadott mezőkben, és ha igen, akkor megtartja azokat a munkákat
                filteredJobs = filteredJobs.Where(j =>
                    (!string.IsNullOrEmpty(j.PositionName) && j.PositionName.ToLower().Contains(searchedWord)) ||
                    (!string.IsNullOrEmpty(j.WorkDesc) && j.WorkDesc.ToLower().Contains(searchedWord)) ||
                    (!string.IsNullOrEmpty(j.CompanyDesc) && j.CompanyDesc.ToLower().Contains(searchedWord)) ||
                    (!string.IsNullOrEmpty(j.Expectations) && j.Expectations.ToLower().Contains(searchedWord)) ||
                    (!string.IsNullOrEmpty(j.Benefs) && j.Benefs.ToLower().Contains(searchedWord)) ||
                    (j.CategoryNavigation != null && !string.IsNullOrEmpty(j.CategoryNavigation.Name) && j.CategoryNavigation.Name.ToLower().Contains(searchedWord)));
            }

            // A filteredJobs listát átalakítja egy új listává, amely tartalmazza a szükséges adatokat a nézet számára
            var jobsList = filteredJobs.Select(j => new
            {
                j.Id,
                CategoryName = j.CategoryNavigation != null ? j.CategoryNavigation.Name : "Nincs kategória",
                j.PositionName,
                j.Date,
                j.DueDate,
                j.IsActive
            }).ToList();

            ViewBag.Jobs = jobsList; // A szűrt munkák listáját átadja a nézetnek
            ViewBag.Categories = categoriesList; // A kategóriák listáját átadja a nézetnek
            ViewBag.SelectedCategory = categoryId; // A kiválasztott kategória azonosítóját átadja a nézetnek
            ViewBag.SearchKeyword = searchKeyword ?? string.Empty; // A keresett szó átadása a nézetnek

            return View("~/Views/UserSites/UserMain.cshtml", user);
        }
        #endregion

        #region OwnMessages
        [HttpGet]
        public async Task<IActionResult> OwnMessages(int id, string filter = "all", string jobFilter = "all")
        {
            if (!IsSameOrAdmin(id))
            {
                return Forbid();
            }

            User? user = await _DBcontext.Users
                .Include(u => u.Cv)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            List<object> pendingNotifications = new List<object>(); // függőben lévő értesítések
            List<object> historicalApplications = new List<object>(); // összes jelentkezés

            string normalizedFilter = (filter ?? "all").ToLower();
            string normalizedJobFilter = (jobFilter ?? "all").ToLower();

            if (user.CvId != null)
            {
                pendingNotifications = await (from japp in _DBcontext.JobApplics
                                              where japp.CvId == user.CvId.Value && japp.Notice == 2
                                              join j in _DBcontext.Jobs on japp.JobId equals j.Id
                                              select new
                                              {
                                                  japp.Id,
                                                  PositionName = j.PositionName,
                                                  ApplicationDate = japp.ApplicationDate,
                                                  Status = japp.Status,
                                                  Notice = japp.Notice
                                              }).Cast<object>().ToListAsync();

                var query = from japp in _DBcontext.JobApplics
                            where japp.CvId == user.CvId.Value
                            join j in _DBcontext.Jobs on japp.JobId equals j.Id
                            select new
                            {
                                japp.Id,
                                PositionName = j.PositionName,
                                ApplicationDate = japp.ApplicationDate,
                                Status = japp.Status,
                                Notice = japp.Notice,
                                IsActive = j.IsActive
                            };

                if (normalizedFilter == "pending")
                {
                    query = query.Where(x => x.Status == 1);
                }
                else if (normalizedFilter == "decided")
                {
                    query = query.Where(x => x.Status == 2 || x.Status == 3);
                }

                if (normalizedJobFilter == "active")
                {
                    query = query.Where(x => x.IsActive);
                }
                else if (normalizedJobFilter == "inactive")
                {
                    query = query.Where(x => !x.IsActive);
                }

                historicalApplications = await query.Cast<object>().ToListAsync();
            }

            ViewBag.PendingNotifications = pendingNotifications;
            ViewBag.Applications = historicalApplications;
            ViewBag.CurrentFilter = normalizedFilter;
            ViewBag.CurrentJobFilter = normalizedJobFilter;

            return View("~/Views/UserSites/OwnMessages.cshtml", user);
        }
        #endregion

        #region OwnCV
        [HttpGet]
        public async Task<IActionResult> OwnCV(int id)
        {
            if (!IsSameOrAdmin(id))
            {
                return Forbid();
            }

            User? user = await _DBcontext.Users
                .Include(u => u.Cv)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            if (user.Cv == null)
            {
                user.Cv = new Cv();
            }

            return View("~/Views/UserSites/OwnCV.cshtml", user);
        }
        #endregion

        #region ViewJob
        [HttpGet]
        public async Task<IActionResult> ViewJob(int userId, int jobId)
        {
            if (!IsSameOrAdmin(userId))
            {
                return Forbid();
            }

            User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            Job? job = await _service.GetJobByIdAsync(jobId);

            if (job == null)
            {
                TempData["ErrorMessage"] = "A keresett állás nem található!";
                return RedirectToAction("UserMain", new { id = userId });
            }

            bool isApplied = false;
            if (user.CvId != null)
            {
                isApplied = await _DBcontext.JobApplics
                    .AnyAsync(ja => ja.JobId == jobId && ja.CvId == user.CvId.Value);
            }

            bool isFav = await _DBcontext.Favs
                .AnyAsync(f => f.JobId == jobId && f.UserId == userId);

            ViewBag.IsApplied = isApplied;
            ViewBag.IsFav = isFav;
            ViewBag.User = user;

            return View("~/Views/UserSites/ViewJob.cshtml", job);
        }
        #endregion

        #region OwnFavs
        [HttpGet]
        public async Task<IActionResult> OwnFavs(int id)
        {
            if (!IsSameOrAdmin(id))
            {
                return Forbid();
            }

            User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            var favJobs = await (from fav in _DBcontext.Favs
                                 where fav.UserId == id
                                 join j in _DBcontext.Jobs on fav.JobId equals j.Id
                                 where j.IsActive == true
                                 join category in _DBcontext.Categories on j.Category equals category.Id into categoryGroup
                                 from c in categoryGroup.DefaultIfEmpty()
                                 select new
                                 {
                                     j.Id,
                                     CategoryName = c != null ? c.Name : "Nincs kategória",
                                     j.PositionName,
                                     j.Date,
                                     j.IsActive
                                 }).ToListAsync();

            ViewBag.FavJobs = favJobs;
            ViewBag.User = user;

            return View("~/Views/UserSites/OwnFavs.cshtml", user);
        }
        #endregion
    }
}