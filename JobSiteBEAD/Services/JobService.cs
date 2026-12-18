using JobSiteBEAD.Models.DB;
using Microsoft.EntityFrameworkCore;

namespace JobSiteBEAD.Services;

public class JobService : IJobService
{
    private readonly BeadJobsDB _dbContext;

    public JobService(BeadJobsDB dbContext)
    {
        _dbContext = dbContext;
    }

    #region GetAllJobsAsync
    public async Task<List<Job>> GetAllJobsAsync()
    {
        return await _dbContext.Jobs
            .Include(j => j.CategoryNavigation)
            .ToListAsync();
    }
    #endregion

    #region GetActiveJobsAsync
    public async Task<List<Job>> GetActiveJobsAsync(int? categoryId = null)
    {
        IQueryable<Job> query = _dbContext.Jobs
            .Include(j => j.CategoryNavigation)
            .Where(j => j.IsActive);

        if (categoryId.HasValue)
        {
            query = query.Where(j => j.Category == categoryId.Value);
        }

        return await query.ToListAsync();
    }
    #endregion

    #region GetFilteredJobsAsync
    public async Task<List<Job>> GetFilteredJobsAsync(string? filter)
    {
        List<Job> allJobs = await GetAllJobsAsync();
        string normalizedFilter = (filter ?? "all").ToLowerInvariant();

        return normalizedFilter switch
        {
            "active" => allJobs.Where(j => j.IsActive).ToList(),
            "inactive" => allJobs.Where(j => !j.IsActive).ToList(),
            _ => allJobs
        };
    }
    #endregion

    #region GetJobByIdAsync
    public async Task<Job?> GetJobByIdAsync(int jobId)
    {
        return await _dbContext.Jobs
            .Include(j => j.CategoryNavigation)
            .FirstOrDefaultAsync(j => j.Id == jobId);
    }
    #endregion

    #region AddJobAsync
    public async Task AddJobAsync(Job job)
    {
        if (ShouldBeInactiveOnCreate(job.Date, job.DueDate))
        {
            job.IsActive = false;
        }

        _dbContext.Jobs.Add(job);
        await _dbContext.SaveChangesAsync();
    }
    #endregion

    #region UpdateJobAsync
    public async Task UpdateJobAsync(Job job)
    {
        _dbContext.Jobs.Update(job);
        await _dbContext.SaveChangesAsync();

        if (!job.IsActive)
        {
            await RejectPendingApplicationsForInactiveJobsAsync(job.Id);
        }
    }
    #endregion

    #region DeleteJobAsync & TryDeleteJobAsync
    public async Task DeleteJobAsync(int jobId)
    {
        Job? job = await _dbContext.Jobs.FirstOrDefaultAsync(j => j.Id == jobId);
        if (job != null)
        {
            _dbContext.Jobs.Remove(job);
            await _dbContext.SaveChangesAsync();
        }
    }

    public async Task<bool> TryDeleteJobAsync(int jobId)
    {
        Job? job = await _dbContext.Jobs.FirstOrDefaultAsync(j => j.Id == jobId);
        if (job == null)
        {
            return false;
        }

        _dbContext.Jobs.Remove(job);
        await _dbContext.SaveChangesAsync();
        return true;
    }
    #endregion

    #region Async Ruling Methods
    public bool IsJobExpiredByDate(Job job)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        return job.DueDate < today;
    }

    public bool CanModifyJob(Job job)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly editCutoff = today.AddDays(7);
        return job.DueDate > editCutoff;
    }

    public bool ShouldBeInactiveOnCreate(DateOnly date, DateOnly dueDate)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        return date < today.AddMonths(-1) || dueDate < today;
    }

    public async Task<int> DeactivateExpiredJobsAsync()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);

        List<Job> expiredJobs = await _dbContext.Jobs
            .Where(j => j.IsActive && j.DueDate < today)
            .ToListAsync();

        if (expiredJobs.Any())
        {
            foreach (Job job in expiredJobs)
            {
                job.IsActive = false;
            }

            await _dbContext.SaveChangesAsync();
        }

        return await RejectPendingApplicationsForInactiveJobsAsync();
    }

    public async Task<int> CleanupExpiredJobsAsync()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly deleteCutoff = today.AddDays(-7);

        List<Job> jobsToDelete = await _dbContext.Jobs
            .Where(j => j.DueDate <= deleteCutoff)
            .ToListAsync();

        if (!jobsToDelete.Any())
        {
            return 0;
        }

        _dbContext.Jobs.RemoveRange(jobsToDelete);
        return await _dbContext.SaveChangesAsync();
    }

    public async Task<int> RejectPendingApplicationsForInactiveJobsAsync(int? jobId = null)
    {
        IQueryable<int> inactiveJobIdsQuery = _dbContext.Jobs
            .Where(j => !j.IsActive)
            .Select(j => j.Id);

        if (jobId.HasValue)
        {
            inactiveJobIdsQuery = inactiveJobIdsQuery.Where(id => id == jobId.Value);
        }

        List<int> inactiveJobIds = await inactiveJobIdsQuery.ToListAsync();
        if (!inactiveJobIds.Any())
        {
            return 0;
        }

        List<JobApplic> pendingApplics = await _dbContext.JobApplics
            .Where(ja => inactiveJobIds.Contains(ja.JobId) && ja.Status != 2 && ja.Status != 3)
            .ToListAsync();

        if (!pendingApplics.Any())
        {
            return 0;
        }

        foreach (JobApplic applic in pendingApplics)
        {
            applic.Status = 3; // Elutasítva
            applic.Notice = 2; // Admin / Rendszer által frissítve
        }

        return await _dbContext.SaveChangesAsync();
    }
    #endregion
}