using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Xml.Linq;

namespace JobSiteBEAD.Controllers
{
    [Authorize]
    public class UserFunctionController : Controller
    {
        private readonly BeadJobsDB _DBcontext;
        private readonly IJobService _service;

        public UserFunctionController(BeadJobsDB DBcontext, IJobService Service)
        {
            _DBcontext = DBcontext;
            _service = Service;
        }

        #region CheckUserAuthorization
        private bool TryGetCurrentUserId(out int userId)
        {
            userId = 0;
            string? claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claimValue, out userId);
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

        #region SaveCv
        private bool AreCvInputsValid(string? contacts, string? introduction, string? experience, string? education)
        {
            int minLength = 10;

            return !string.IsNullOrWhiteSpace(contacts) && contacts.Trim().Length >= minLength
                && !string.IsNullOrWhiteSpace(introduction) && introduction.Trim().Length >= minLength
                && !string.IsNullOrWhiteSpace(experience) && experience.Trim().Length >= minLength
                && !string.IsNullOrWhiteSpace(education) && education.Trim().Length >= minLength;
        }

        [HttpPost]
        public async Task<IActionResult> SaveCv(int id, string contacts, string introduction, string experience, string education)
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
                TempData["ErrorMessage"] = "A felhasználó nem található!";
                return RedirectToAction("Login", "LoginC");
            }

            if (!AreCvInputsValid(contacts, introduction, experience, education))
            {
                TempData["ErrorMessage"] = "Minden mező kitöltése kötelező (legalább 10 karakter)!";
                return RedirectToAction("OwnCV", "UserNav", new { id = user.Id });
            }

            if (user.Cv == null)
            {
                Cv newCv = new Cv
                {
                    Contacts = contacts,
                    Introduction = introduction,
                    Experience = experience,
                    Education = education
                };

                _DBcontext.Cvs.Add(newCv);
                await _DBcontext.SaveChangesAsync();

                user.CvId = newCv.Id;
                _DBcontext.Users.Update(user);
                await _DBcontext.SaveChangesAsync();
            }
            else
            {
                user.Cv.Contacts = contacts;
                user.Cv.Introduction = introduction;
                user.Cv.Experience = experience;
                user.Cv.Education = education;

                _DBcontext.Cvs.Update(user.Cv);
                await _DBcontext.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Az önéletrajz sikeresen mentve!";

            return RedirectToAction("OwnCV", "UserNav", new { id = user.Id });
        }
        #endregion

        #region ApplyForJob
        [HttpPost]
        public async Task<IActionResult> ApplyForJob(int userId, int jobId)
        {
            if (!IsSameOrAdmin(userId))
            {
                return Forbid();
            }

            User? user = await _DBcontext.Users
                .Include(u => u.Cv)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return RedirectToAction("Login", "LoginC");
            }

            Job? job = await _service.GetJobByIdAsync(jobId);
            if (job == null || !job.IsActive)
            {
                TempData["ErrorMessage"] = "Erre az állásra már nem lehet jelentkezni, mert inaktív vagy nem található.";
                return RedirectToAction("UserMain", "UserNav", new { id = userId });
            }

            if (user.Cv == null || user.CvId == null ||
                string.IsNullOrWhiteSpace(user.Cv.Contacts) ||
                string.IsNullOrWhiteSpace(user.Cv.Introduction) ||
                string.IsNullOrWhiteSpace(user.Cv.Experience) ||
                string.IsNullOrWhiteSpace(user.Cv.Education))
            {
                TempData["ErrorMessage"] = "A jelentkezéshez előbb teljesen töltsd ki az önéletrajzodat (Minden mező kitöltése kötelező)!";
                return RedirectToAction("ViewJob", "UserNav", new { userId = userId, jobId = jobId });
            }

            int cvId = user.CvId.Value;
            bool alreadyApplied = await _DBcontext.JobApplics
                .AnyAsync(japp => japp.JobId == jobId && japp.CvId == cvId);

            if (!alreadyApplied)
            {
                JobApplic jobApplic = new JobApplic
                {
                    JobId = jobId,
                    CvId = cvId,
                    ApplicationDate = DateTime.Now,
                    Status = 1,
                    Notice = 1
                };

                _DBcontext.JobApplics.Add(jobApplic);
                await _DBcontext.SaveChangesAsync();
                TempData["SuccessMessage"] = "Sikeres jelentkezés az állásra!";
            }
            else
            {
                TempData["ErrorMessage"] = "Erre az állásra már jelentkeztél korábban!";
            }

            return RedirectToAction("ViewJob", "UserNav", new { userId = userId, jobId = jobId });
        }
        #endregion

        #region ToggleFav
        [HttpPost]
        public async Task<IActionResult> ToggleFav(int userId, int jobId)
        {
            if (!IsSameOrAdmin(userId))
            {
                return Forbid();
            }

            Fav? fav = await _DBcontext.Favs
                .FirstOrDefaultAsync(f => f.UserId == userId && f.JobId == jobId);

            if (fav != null)
            {
                _DBcontext.Favs.Remove(fav);
                TempData["SuccessMessage"] = "Eltávolítva a kedvencekből.";
            }
            else
            {
                Fav newFav = new Fav
                {
                    UserId = userId,
                    JobId = jobId
                };
                _DBcontext.Favs.Add(newFav);
                TempData["SuccessMessage"] = "Hozzáadva a kedvencekhez!";
            }

            await _DBcontext.SaveChangesAsync();
            return RedirectToAction("ViewJob", "UserNav", new { userId, jobId });
        }
        #endregion

        #region ExportJobXml
        [HttpPost]
        public async Task<IActionResult> ExportJobXml(int userId, int jobId)
        {
            if (!IsSameOrAdmin(userId))
            {
                return Forbid();
            }

            User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == userId);
            Job? job = await _service.GetJobByIdAsync(jobId);

            if (user == null || job == null)
            {
                TempData["ErrorMessage"] = "Hiba történt az XML exportálás során.";
                return RedirectToAction("UserMain", "UserNav", new { id = userId });
            }

            XDocument xmlDoc = new XDocument(
                new XElement("JobDetails",
                    new XElement("JobId", job.Id),
                    new XElement("PositionName", job.PositionName),
                    new XElement("Category", job.CategoryNavigation?.Name ?? "Nincs kategória"),
                    new XElement("Date", job.Date.ToString("yyyy-MM-dd")),
                    new XElement("WorkDescription", job.WorkDesc),
                    new XElement("CompanyDescription", job.CompanyDesc),
                    new XElement("Expectations", job.Expectations),
                    new XElement("Benefits", job.Benefs),
                    new XElement("IsActive", job.IsActive)
                )
            );

            string fileName = $"{user.UserName}_{job.Id}.xml";
            byte[] xmlBytes = System.Text.Encoding.UTF8.GetBytes(xmlDoc.ToString());
            return File(xmlBytes, "application/xml", fileName);
        }
        #endregion

        #region DeleteOrMarkMessagesSeen
        [HttpPost]
        public async Task<IActionResult> DeleteOrMarkMessagesSeen(int userId, int[] selectedMessages)
        {
            if (!IsSameOrAdmin(userId))
            {
                return Forbid();
            }

            if (selectedMessages != null && selectedMessages.Length > 0)
            {
                User? user = await _DBcontext.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user?.CvId != null)
                {
                    int cvId = user.CvId.Value;
                    List<JobApplic> messagesToUpdate = await _DBcontext.JobApplics
                        .Where(ja => selectedMessages.Contains(ja.Id) && ja.CvId == cvId && ja.Notice == 2)
                        .ToListAsync();

                    if (messagesToUpdate.Any())
                    {
                        foreach (JobApplic msg in messagesToUpdate)
                        {
                            msg.Notice = 3;
                        }

                        await _DBcontext.SaveChangesAsync();
                        TempData["SuccessMessage"] = "A kiválasztott üzenetek sikeresen törölve lettek az értesítések közül!";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Nem lett érvényes üzenet kiválasztva!";
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Nem lett érvényes üzenet kiválasztva!";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Kérlek jelölj ki legalább egy üzenetet!";
            }

            return RedirectToAction("OwnMessages", "UserNav", new { id = userId });
        }
        #endregion

        #region DeleteOwnAccount
        [HttpPost]
        public async Task<IActionResult> DeleteOwnAccount(int userId)
        {
            if (!TryGetCurrentUserId(out int currentUserId) || currentUserId != userId)
            {
                return Forbid();
            }

            User? userToDelete = await _DBcontext.Users
                .Include(u => u.Favs)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (userToDelete == null)
            {
                TempData["ErrorMessage"] = "A felhasználó nem található!";
                return RedirectToAction("Login", "LoginC");
            }

            if (userToDelete.Favs.Any())
            {
                _DBcontext.Favs.RemoveRange(userToDelete.Favs);
            }

            if (userToDelete.CvId != null)
            {
                IQueryable<JobApplic> applics = _DBcontext.JobApplics.Where(ja => ja.CvId == userToDelete.CvId.Value);
                _DBcontext.JobApplics.RemoveRange(applics);

                Cv? cv = await _DBcontext.Cvs.FirstOrDefaultAsync(c => c.Id == userToDelete.CvId.Value);
                if (cv != null)
                {
                    _DBcontext.Cvs.Remove(cv);
                }
            }

            _DBcontext.Users.Remove(userToDelete);
            await _DBcontext.SaveChangesAsync();

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["SuccessMessage"] = "A fiókod sikeresen törölve lett.";
            return RedirectToAction("Login", "LoginC");
        }
        #endregion
    }
}