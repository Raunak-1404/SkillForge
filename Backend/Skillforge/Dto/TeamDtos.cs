namespace Skillforge.Dto;

public class CreateTeamDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateTeamDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<int> EmployeeIds { get; set; } = new();
}

public class TeamMemberDto
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class AssignedCourseDto
{
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public DateTime? Deadline { get; set; }
}

public class TeamResponseDto
{
    public int TeamId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ManagerId { get; set; }
    public string ManagerName { get; set; } = string.Empty;
    public List<TeamMemberDto> Members { get; set; } = new();
    public List<AssignedCourseDto> AssignedCourses { get; set; } = new();
}

public class TeamAssignCourseDto
{
    public int CourseId { get; set; }
    public DateTime? Deadline { get; set; }
}

public class TeamAssignCourseToMemberDto
{
    public int CourseId { get; set; }
}

public class SetDeadlineDto
{
    public DateTime? Deadline { get; set; }
}

/// <summary>Per-member attendance summary for a single course in the team.</summary>
public class TeamMemberAttendanceDto
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public string LastAttendance { get; set; } = "—";
    public DateTime? LastDate { get; set; }
}
