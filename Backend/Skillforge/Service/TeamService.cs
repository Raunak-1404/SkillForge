using Skillforge.Domain;
using Skillforge.Dto;
using Skillforge.Repository;

namespace Skillforge.Service;

public class TeamService : ITeamService
{
    private readonly ITeamRepository _teamRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly INotificationRepository _notificationRepository;

    public TeamService(
        ITeamRepository teamRepository,
        IEnrollmentRepository enrollmentRepository,
        INotificationRepository notificationRepository)
    {
        _teamRepository = teamRepository;
        _enrollmentRepository = enrollmentRepository;
        _notificationRepository = notificationRepository;
    }

    public async Task<List<TeamResponseDto>> GetMyTeamsAsync(int managerId)
    {
        var teams = await _teamRepository.GetByManagerAsync(managerId);
        return teams.Select(MapToDto).ToList();
    }

    public async Task<TeamResponseDto?> GetTeamByIdAsync(int teamId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId) return null;
        return MapToDto(team);
    }

    public async Task<TeamResponseDto> CreateTeamAsync(CreateTeamDto dto, int managerId)
    {
        var team = new Team
        {
            Name = dto.Name,
            Description = dto.Description,
            ManagerID = managerId
        };

        var created = await _teamRepository.CreateAsync(team);
        var full = await _teamRepository.GetByIdAsync(created.TeamID);
        return MapToDto(full!);
    }

    public async Task<TeamResponseDto> UpdateTeamAsync(int teamId, UpdateTeamDto dto, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        // Capture existing member IDs before update to detect newly added members
        var existingMemberIds = team.Members.Select(m => m.EmployeeID).ToHashSet();

        team.Name = dto.Name;
        team.Description = dto.Description;
        await _teamRepository.UpdateAsync(team);
        await _teamRepository.SetMembersAsync(teamId, dto.EmployeeIds);

        // Notify newly added members
        var newMemberIds = dto.EmployeeIds.Where(id => !existingMemberIds.Contains(id)).ToList();
        foreach (var empId in newMemberIds)
        {
            await _notificationRepository.AddAsync(new Notification
            {
                UserID      = empId,
                Message     = $"You have been added to the team \"{team.Name}\".",
                Category    = "Team",
                Status      = "Unread",
                CreatedDate = DateTime.UtcNow
            });
        }

        var updated = await _teamRepository.GetByIdAsync(teamId);
        return MapToDto(updated!);
    }

    public async Task DeleteTeamAsync(int teamId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        await _teamRepository.DeleteAsync(teamId);
    }

    public async Task AssignCourseToTeamAsync(int teamId, int courseId, DateTime? deadline, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        var course = await _enrollmentRepository.GetByIdAsync(courseId);
        if (course == null)
            throw new KeyNotFoundException("Course not found.");

        if (course.Status == false)
            throw new InvalidOperationException("Course is closed for enrollment.");

        // Record the course as assigned to this team (idempotent)
        var alreadyAssigned = await _teamRepository.TeamCourseExistsAsync(teamId, courseId);
        if (!alreadyAssigned)
            await _teamRepository.AddTeamCourseAsync(teamId, courseId, deadline);
        else if (deadline.HasValue)
            await _teamRepository.SetTeamCourseDeadlineAsync(teamId, courseId, deadline);

        foreach (var member in team.Members)
        {
            var alreadyEnrolled = await _enrollmentRepository.ExistsAsync(courseId, member.EmployeeID);
            if (alreadyEnrolled) continue;

            // Auto-approved: Status = true, no trainer permission needed
            await _enrollmentRepository.AddAsync(new Enrollment
            {
                CourseID       = courseId,
                EmployeeID     = member.EmployeeID,
                EnrollmentDate = DateTime.UtcNow,
                Status         = true
            });

            // Notify member
            await _notificationRepository.AddAsync(new Notification
            {
                UserID      = member.EmployeeID,
                CourseID    = courseId,
                Message     = $"Course \"{course.Title}\" has been assigned to your team \"{team.Name}\". You are now enrolled.",
                Category    = "Enrollment",
                Status      = "Unread",
                CreatedDate = DateTime.UtcNow
            });
        }
    }

    public async Task<List<TeamResponseDto>> GetTeamsForMemberAsync(int employeeId)
    {
        var teams = await _teamRepository.GetByMemberAsync(employeeId);
        return teams.Select(MapToDto).ToList();
    }

    public async Task<bool> AssignCourseToMemberAsync(int teamId, int employeeId, int courseId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        if (!team.Members.Any(m => m.EmployeeID == employeeId))
            throw new InvalidOperationException("Employee is not a member of this team.");

        var course = await _enrollmentRepository.GetByIdAsync(courseId);
        if (course == null)
            throw new KeyNotFoundException("Course not found.");

        if (course.Status == false)
            throw new InvalidOperationException("Course is closed for enrollment.");

        // Always record the course as a team-tracked course so it appears in the team section
        var alreadyTeamCourse = await _teamRepository.TeamCourseExistsAsync(teamId, courseId);
        if (!alreadyTeamCourse)
            await _teamRepository.AddTeamCourseAsync(teamId, courseId);

        var alreadyEnrolled = await _enrollmentRepository.ExistsAsync(courseId, employeeId);
        if (!alreadyEnrolled)
        {
            // Auto-approved: Status = true, no trainer permission needed
            await _enrollmentRepository.AddAsync(new Enrollment
            {
                CourseID       = courseId,
                EmployeeID     = employeeId,
                EnrollmentDate = DateTime.UtcNow,
                Status         = true
            });

            await _notificationRepository.AddAsync(new Notification
            {
                UserID      = employeeId,
                CourseID    = courseId,
                Message     = $"You have been individually enrolled in \"{course.Title}\" by your manager.",
                Category    = "Enrollment",
                Status      = "Unread",
                CreatedDate = DateTime.UtcNow
            });
        }

        return alreadyEnrolled;
    }

    public async Task RemoveCourseFromTeamAsync(int teamId, int courseId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        var removed = await _teamRepository.RemoveTeamCourseAsync(teamId, courseId);
        if (!removed)
            throw new KeyNotFoundException("Course is not assigned to this team.");
    }

    public async Task<List<TeamMemberAttendanceDto>> GetTeamAttendanceAsync(int teamId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        var memberIds  = team.Members.Select(m => m.EmployeeID).ToList();
        var courseIds  = team.AssignedCourses.Select(tc => tc.CourseID).ToList();

        if (memberIds.Count == 0 || courseIds.Count == 0)
            return new List<TeamMemberAttendanceDto>();

        var enrollments = await _enrollmentRepository.GetEnrollmentsByMembersAndCoursesAsync(memberIds, courseIds);

        var result = new List<TeamMemberAttendanceDto>();

        foreach (var member in team.Members)
        {
            foreach (var tc in team.AssignedCourses)
            {
                var enrollment = enrollments.FirstOrDefault(e =>
                    e.EmployeeID == member.EmployeeID && e.CourseID == tc.CourseID);

                int presentCount = 0, absentCount = 0;
                DateTime? lastDate = null;
                string lastAttendance = "—";

                if (enrollment != null && enrollment.Attendances.Any())
                {
                    presentCount = enrollment.Attendances.Count(a => a.Status == AttendanceStatus.Present);
                    absentCount  = enrollment.Attendances.Count(a => a.Status == AttendanceStatus.Absent);
                    var last     = enrollment.Attendances.OrderByDescending(a => a.AttendanceDate).First();
                    lastDate     = last.AttendanceDate;
                    lastAttendance = last.Status.ToString();
                }

                result.Add(new TeamMemberAttendanceDto
                {
                    EmployeeId     = member.EmployeeID,
                    EmployeeName   = member.EmployeeNavigation?.Name ?? string.Empty,
                    CourseId       = tc.CourseID,
                    CourseName     = tc.CourseNavigation?.Title ?? string.Empty,
                    PresentCount   = presentCount,
                    AbsentCount    = absentCount,
                    LastAttendance = lastAttendance,
                    LastDate       = lastDate.HasValue
                        ? DateTime.SpecifyKind(lastDate.Value, DateTimeKind.Utc)
                        : null
                });
            }
        }

        return result;
    }

    public async Task WithdrawMemberAsync(int teamId, int employeeId, int courseId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        if (!team.Members.Any(m => m.EmployeeID == employeeId))
            throw new InvalidOperationException("Employee is not a member of this team.");

        var withdrawn = await _enrollmentRepository.WithdrawEnrollmentAsync(courseId, employeeId);
        if (!withdrawn)
            throw new KeyNotFoundException("Enrollment not found.");

        var course = await _enrollmentRepository.GetByIdAsync(courseId);
        var courseName = course?.Title ?? "the course";

        await _notificationRepository.AddAsync(new Notification
        {
            UserID      = employeeId,
            CourseID    = courseId,
            Message     = $"Your enrollment in \"{courseName}\" has been withdrawn by your manager.",
            Category    = "Enrollment",
            Status      = "Unread",
            CreatedDate = DateTime.UtcNow
        });
    }

    public async Task CompleteMemberAsync(int teamId, int employeeId, int courseId, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        if (!team.Members.Any(m => m.EmployeeID == employeeId))
            throw new InvalidOperationException("Employee is not a member of this team.");

        var completed = await _enrollmentRepository.CompleteEnrollmentAsync(courseId, employeeId);
        if (!completed)
            throw new KeyNotFoundException("Enrollment not found.");

        var course = await _enrollmentRepository.GetByIdAsync(courseId);
        var courseName = course?.Title ?? "the course";

        await _notificationRepository.AddAsync(new Notification
        {
            UserID      = employeeId,
            CourseID    = courseId,
            Message     = $"Your enrollment in \"{courseName}\" has been marked as complete by your manager.",
            Category    = "Enrollment",
            Status      = "Unread",
            CreatedDate = DateTime.UtcNow
        });
    }

    public async Task SetDeadlineAsync(int teamId, int courseId, DateTime? deadline, int managerId)
    {
        var team = await _teamRepository.GetByIdAsync(teamId);
        if (team == null || team.ManagerID != managerId)
            throw new KeyNotFoundException("Team not found.");

        var tc = await _teamRepository.GetTeamCourseAsync(teamId, courseId);
        if (tc == null)
            throw new KeyNotFoundException("Course is not assigned to this team.");

        await _teamRepository.SetTeamCourseDeadlineAsync(teamId, courseId, deadline);
    }

    private static TeamResponseDto MapToDto(Team team) => new TeamResponseDto
    {
        TeamId      = team.TeamID,
        Name        = team.Name,
        Description = team.Description,
        ManagerId   = team.ManagerID,
        ManagerName = team.ManagerNavigation?.Name ?? string.Empty,
        Members     = team.Members.Select(m => new TeamMemberDto
        {
            EmployeeId   = m.EmployeeID,
            EmployeeName = m.EmployeeNavigation?.Name ?? string.Empty,
            Email        = m.EmployeeNavigation?.Email ?? string.Empty
        }).ToList(),
        AssignedCourses = team.AssignedCourses.Select(tc => new AssignedCourseDto
        {
            CourseId   = tc.CourseID,
            CourseName = tc.CourseNavigation?.Title ?? string.Empty,
            Deadline   = tc.Deadline
        }).ToList()
    };
}
