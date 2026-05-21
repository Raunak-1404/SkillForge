using Microsoft.EntityFrameworkCore;
using Skillforge.Data;
using Skillforge.Domain;

namespace Skillforge.Repository;

public class TeamRepository : ITeamRepository
{
    private readonly SkillForgeDB _context;

    public TeamRepository(SkillForgeDB context)
    {
        _context = context;
    }

    public async Task<List<Team>> GetByManagerAsync(int managerId)
    {
        return await _context.Teams
            .Include(t => t.ManagerNavigation)
            .Include(t => t.Members)
                .ThenInclude(m => m.EmployeeNavigation)
            .Include(t => t.AssignedCourses)
                .ThenInclude(tc => tc.CourseNavigation)
            .Where(t => t.ManagerID == managerId)
            .ToListAsync();
    }

    public async Task<Team?> GetByIdAsync(int teamId)
    {
        return await _context.Teams
            .Include(t => t.ManagerNavigation)
            .Include(t => t.Members)
                .ThenInclude(m => m.EmployeeNavigation)
            .Include(t => t.AssignedCourses)
                .ThenInclude(tc => tc.CourseNavigation)
            .FirstOrDefaultAsync(t => t.TeamID == teamId);
    }

    public async Task<Team> CreateAsync(Team team)
    {
        await _context.Teams.AddAsync(team);
        await _context.SaveChangesAsync();
        return team;
    }

    public async Task UpdateAsync(Team team)
    {
        _context.Teams.Update(team);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int teamId)
    {
        var team = await _context.Teams.FindAsync(teamId);
        if (team != null)
        {
            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();
        }
    }

    public async Task SetMembersAsync(int teamId, List<int> employeeIds)
    {
        var existing = await _context.TeamMembers
            .Where(m => m.TeamID == teamId)
            .ToListAsync();

        _context.TeamMembers.RemoveRange(existing);

        var newMembers = employeeIds.Select(eid => new TeamMember
        {
            TeamID = teamId,
            EmployeeID = eid
        });

        await _context.TeamMembers.AddRangeAsync(newMembers);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Team>> GetByMemberAsync(int employeeId)
    {
        return await _context.Teams
            .Include(t => t.ManagerNavigation)
            .Include(t => t.Members)
                .ThenInclude(m => m.EmployeeNavigation)
            .Include(t => t.AssignedCourses)
                .ThenInclude(tc => tc.CourseNavigation)
            .Where(t => t.Members.Any(m => m.EmployeeID == employeeId))
            .ToListAsync();
    }

    public async Task<bool> TeamCourseExistsAsync(int teamId, int courseId)
    {
        return await _context.TeamCourses
            .AnyAsync(tc => tc.TeamID == teamId && tc.CourseID == courseId);
    }

    public async Task AddTeamCourseAsync(int teamId, int courseId, DateTime? deadline = null)
    {
        await _context.TeamCourses.AddAsync(new TeamCourse
        {
            TeamID = teamId,
            CourseID = courseId,
            Deadline = deadline
        });
        await _context.SaveChangesAsync();
    }

    public async Task<bool> RemoveTeamCourseAsync(int teamId, int courseId)
    {
        var tc = await _context.TeamCourses
            .FirstOrDefaultAsync(x => x.TeamID == teamId && x.CourseID == courseId);
        if (tc == null) return false;
        _context.TeamCourses.Remove(tc);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<TeamCourse?> GetTeamCourseAsync(int teamId, int courseId)
        => await _context.TeamCourses
            .FirstOrDefaultAsync(x => x.TeamID == teamId && x.CourseID == courseId);

    public async Task SetTeamCourseDeadlineAsync(int teamId, int courseId, DateTime? deadline)
    {
        var tc = await _context.TeamCourses
            .FirstOrDefaultAsync(x => x.TeamID == teamId && x.CourseID == courseId);
        if (tc != null)
        {
            tc.Deadline = deadline;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<Team>> GetTeamsByMemberAndCourseAsync(int employeeId, int courseId)
        => await _context.Teams
            .Where(t => t.Members.Any(m => m.EmployeeID == employeeId)
                     && t.AssignedCourses.Any(tc => tc.CourseID == courseId))
            .ToListAsync();
}
