using Skillforge.Domain;

namespace Skillforge.Repository;

public interface ITeamRepository
{
    Task<List<Team>> GetByManagerAsync(int managerId);
    Task<Team?> GetByIdAsync(int teamId);
    Task<Team> CreateAsync(Team team);
    Task UpdateAsync(Team team);
    Task DeleteAsync(int teamId);
    Task SetMembersAsync(int teamId, List<int> employeeIds);
    Task AddTeamCourseAsync(int teamId, int courseId, DateTime? deadline = null);
    Task<bool> TeamCourseExistsAsync(int teamId, int courseId);
    Task<List<Team>> GetByMemberAsync(int employeeId);
    Task<bool> RemoveTeamCourseAsync(int teamId, int courseId);
    Task<TeamCourse?> GetTeamCourseAsync(int teamId, int courseId);
    Task SetTeamCourseDeadlineAsync(int teamId, int courseId, DateTime? deadline);
    Task<List<Team>> GetTeamsByMemberAndCourseAsync(int employeeId, int courseId);
}
