using Skillforge.Dto;

namespace Skillforge.Service;

public interface ITeamService
{
    Task<List<TeamResponseDto>> GetMyTeamsAsync(int managerId);
    Task<TeamResponseDto?> GetTeamByIdAsync(int teamId, int managerId);
    Task<TeamResponseDto> CreateTeamAsync(CreateTeamDto dto, int managerId);
    Task<TeamResponseDto> UpdateTeamAsync(int teamId, UpdateTeamDto dto, int managerId);
    Task DeleteTeamAsync(int teamId, int managerId);
    Task AssignCourseToTeamAsync(int teamId, int courseId, DateTime? deadline, int managerId);
    /// <summary>Returns true if the employee was already enrolled (informational), false if newly enrolled.</summary>
    Task<bool> AssignCourseToMemberAsync(int teamId, int employeeId, int courseId, int managerId);
    Task<List<TeamResponseDto>> GetTeamsForMemberAsync(int employeeId);
    Task RemoveCourseFromTeamAsync(int teamId, int courseId, int managerId);
    Task<List<TeamMemberAttendanceDto>> GetTeamAttendanceAsync(int teamId, int managerId);
    Task WithdrawMemberAsync(int teamId, int employeeId, int courseId, int managerId);
    Task CompleteMemberAsync(int teamId, int employeeId, int courseId, int managerId);
    Task SetDeadlineAsync(int teamId, int courseId, DateTime? deadline, int managerId);
}
