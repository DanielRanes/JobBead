using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScottPlot;

namespace JobSiteBEAD.Controllers
{
    [Authorize(Roles = "Admin")] // Csak az "Admin" rangú felhasználók férhetnek hozzá az AdminNavController-hez
    public class AdminNavController : Controller
    {
        private readonly BeadJobsDB _DBcontext;
        private readonly IJobService _service;

        public AdminNavController(BeadJobsDB DBcontext, IJobService Service)
        {
            _DBcontext = DBcontext;
            _service = Service;
        }

        #region AdminMain
        [HttpGet]
        public async Task<IActionResult> AdminMain(int id, string filter = "all")
        {
            User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            await _service.CleanupExpiredJobsAsync();
            await _service.DeactivateExpiredJobsAsync();

            string normalizedFilter = string.IsNullOrWhiteSpace(filter) ? "all" : filter.ToLowerInvariant();
            List<Job> filteredJobs = await _service.GetFilteredJobsAsync(normalizedFilter);
            List<Job> allJobs = normalizedFilter == "all" ? filteredJobs : await _service.GetAllJobsAsync();

            var jobsList = filteredJobs.Select(j => new
            {
                j.Id,
                CategoryName = j.CategoryNavigation != null ? j.CategoryNavigation.Name : "Nincs kategória",
                j.PositionName,
                j.Date,
                j.DueDate,
                j.IsActive
            }).ToList();

            ViewBag.Jobs = jobsList;
            ViewBag.CurrentFilter = normalizedFilter;
            ViewBag.ChartImageBase64 = ChartBuilder(allJobs);

            return View("~/Views/AdminSites/AdminMain.cshtml", user);
        }
        #endregion

        #region AdminNewJobs
        [HttpGet]
        public async Task<IActionResult> AdminNewJobs(int id)
        {
            User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            ViewBag.Categories = await _DBcontext.Categories.ToListAsync();
            return View("~/Views/AdminSites/AdminNewJobs.cshtml", user);
        }
        #endregion

        #region AdminCategories
        [HttpGet]
        public async Task<IActionResult> AdminCategories(int id)
        {
            User? admin = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (admin == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            ViewBag.Categories = await _DBcontext.Categories.ToListAsync();
            return View("~/Views/AdminSites/AdminCategories.cshtml", admin);
        }
        #endregion

        #region ViewAplics
        [HttpGet]
        public async Task<IActionResult> ViewAplics(int id, string filter = "all")
        {
            User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            await _service.DeactivateExpiredJobsAsync();

            var query = from ja in _DBcontext.JobApplics
                        join j in _DBcontext.Jobs on ja.JobId equals j.Id
                        join cv in _DBcontext.Cvs on ja.CvId equals cv.Id
                        join u in _DBcontext.Users on cv.Id equals u.CvId
                        where u.Rank == "User" && ja.Status != 2 && ja.Status != 3
                        select new
                        {
                            ja.Id,
                            JobTitle = j.PositionName,
                            UserName = u.UserName,
                            CvContacts = cv.Contacts,
                            CvIntro = cv.Introduction,
                            ja.Status,
                            IsActive = j.IsActive
                        };

            if (filter == "active")
            {
                query = query.Where(x => x.IsActive);
            }
            else if (filter == "inactive")
            {
                query = query.Where(x => !x.IsActive);
            }

            ViewBag.Applications = await query.ToListAsync();
            ViewBag.CurrentFilter = filter;

            return View("~/Views/AdminSites/ViewAplics.cshtml", user);
        }
        #endregion

        #region OverviewAplic
        [HttpGet]
        public async Task<IActionResult> OverviewAplic(int adminId, int aplicId)
        {
            User? admin = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == adminId);
            if (admin == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            JobApplic? application = await _DBcontext.JobApplics
                .Include(ja => ja.Job)
                .Include(ja => ja.Cv)
                .FirstOrDefaultAsync(ja => ja.Id == aplicId);

            if (application == null)
            {
                TempData["ErrorMessage"] = "A jelentkezés nem található!";
                return RedirectToAction("ViewAplics", new { id = adminId });
            }

            User? applicant = await _DBcontext.Users.FirstOrDefaultAsync(u => u.CvId == application.CvId);
            if (applicant == null || applicant.Rank != "User" || applicant.Id == adminId)
            {
                TempData["ErrorMessage"] = "Ez a jelentkezés nem megtekinthető!";
                return RedirectToAction("ViewAplics", new { id = adminId });
            }

            ViewBag.Admin = admin;
            ViewBag.Applicant = applicant;

            return View("~/Views/AdminSites/OverviewAplic.cshtml", application);
        }
        #endregion

        #region ModifyJobs
        [HttpGet]
        public async Task<IActionResult> ModifyJobs(int id, int jobId)
        {
            User? admin = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (admin == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            Job? job = await _service.GetJobByIdAsync(jobId);
            if (job == null)
            {
                TempData["ErrorMessage"] = "A keresett állás nem található!";
                return RedirectToAction("AdminMain", new { id = id });
            }

            if (_service.IsJobExpiredByDate(job) && job.IsActive)
            {
                job.IsActive = false;
                await _service.UpdateJobAsync(job);
            }

            if (!_service.CanModifyJob(job))
            {
                TempData["ErrorMessage"] = "Ez az álláshirdetés a lejárat előtti 7 napon belül (vagy már lejártként) nem szerkeszthető!";
                return RedirectToAction("AdminMain", new { id = id });
            }

            ViewBag.Categories = await _DBcontext.Categories.ToListAsync();
            ViewBag.Admin = admin;

            return View("~/Views/AdminSites/ModifyJobs.cshtml", job);
        }
        #endregion

        #region AllUsers
        [HttpGet]
        public async Task<IActionResult> AllUsers(int id)
        {
            User? currentAdmin = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (currentAdmin == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            ViewBag.Users = await _DBcontext.Users
                .Where(u => u.Id != id)
                .ToListAsync();

            return View("~/Views/AdminSites/AllUsers.cshtml", currentAdmin);
        }
        #endregion

        #region ModifyUser
        [HttpGet]
        public async Task<IActionResult> ModifyUser(int adminId, int userId)
        {
            User? currentAdmin = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == adminId);
            if (currentAdmin == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            User? targetUser = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (targetUser == null)
            {
                TempData["ErrorMessage"] = "A keresett felhasználó nem található!";
                return RedirectToAction("AllUsers", new { id = adminId });
            }

            ViewBag.Admin = currentAdmin;
            return View("~/Views/AdminSites/ModifyUser.cshtml", targetUser);
        }
        #endregion

        #region ChartHelper
        private string? ChartBuilder(List<Job> jobs)
        {
            var chartData = jobs.Select(j => new
            {
                PositionName = j.PositionName,
                ApplicantCount = _DBcontext.JobApplics.Count(ja => ja.JobId == j.Id)
            }).ToList();

            if (chartData.Count == 0)
            {
                return null;
            }

            ScottPlot.Plot plt = new();
            double[] values = chartData.Select(x => (double)x.ApplicantCount).ToArray();
            string[] labels = chartData.Select(x => x.PositionName).ToArray();

            var barPlot = plt.Add.Bars(values);
            foreach (var bar in barPlot.Bars)
            {
                bar.Label = bar.Value.ToString("0");
                bar.FillColor = ScottPlot.Colors.SteelBlue;
            }

            barPlot.ValueLabelStyle.Bold = true;
            barPlot.ValueLabelStyle.FontSize = 14;

            ScottPlot.Tick[] ticks = labels.Select((label, i) => new ScottPlot.Tick(i, label)).ToArray();
            plt.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks);
            plt.Axes.Bottom.MajorTickStyle.Length = 0;

            plt.Axes.Bottom.TickLabelStyle.Rotation = 25;
            plt.Axes.Bottom.TickLabelStyle.Alignment = ScottPlot.Alignment.MiddleLeft;
            plt.Axes.Bottom.TickLabelStyle.FontSize = 11;
            plt.Axes.Bottom.MinimumSize = 120;

            double maxVal = values.Length > 0 ? values.Max() : 1;
            plt.Axes.SetLimitsY(bottom: 0, top: maxVal + 1);

            plt.YLabel("Jelentkezők száma (fő)");
            byte[] pngBytes = plt.GetImageBytes(1200, 520, ScottPlot.ImageFormat.Png);
            return $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
        }
        #endregion
    }
}