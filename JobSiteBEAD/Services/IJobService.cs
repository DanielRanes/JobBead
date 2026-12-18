using JobSiteBEAD.Models.DB;

namespace JobSiteBEAD.Services;

public interface IJobService
{
    Task<List<Job>> GetAllJobsAsync();
    Task<List<Job>> GetActiveJobsAsync(int? categoryId = null);
    Task<List<Job>> GetFilteredJobsAsync(string? filter);
    Task<Job?> GetJobByIdAsync(int jobId);
    Task AddJobAsync(Job job);
    Task UpdateJobAsync(Job job);
    Task DeleteJobAsync(int jobId);
    Task<bool> TryDeleteJobAsync(int jobId);
    bool IsJobExpiredByDate(Job job);
    bool CanModifyJob(Job job);
    bool ShouldBeInactiveOnCreate(DateOnly date, DateOnly dueDate);
    Task<int> DeactivateExpiredJobsAsync();
    Task<int> CleanupExpiredJobsAsync();
    Task<int> RejectPendingApplicationsForInactiveJobsAsync(int? jobId = null);
}