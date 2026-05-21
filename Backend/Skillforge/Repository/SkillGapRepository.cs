using Microsoft.EntityFrameworkCore;
using Skillforge.Data;
using Skillforge.Domain;

namespace Skillforge.Repository
{
    public class SkillGapRepository : ISkillGapRepository
    {
        private readonly SkillForgeDB _context;

        public SkillGapRepository(SkillForgeDB context)
        {
            _context = context;
        }

        public async Task<IEnumerable<SkillGap>> GetAllGapsAsync(
            DateTime? startDate,
            DateTime? endDate,
            int? employeeId = null,
            int? competencyId = null,
            int? gapLevel = null,
            string status = null)
        {
            var query = _context.SkillGaps
                .Include(g => g.Employee)
                .Include(g => g.Competency)
                .Include(g => g.TrainingCourse)
                .Include(g => g.ClosedBy)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(g => g.DateIdentified >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(g => g.DateIdentified <= endDate.Value);

            if (employeeId.HasValue)
                query = query.Where(g => g.EmployeeID == employeeId.Value);

            if (competencyId.HasValue)
                query = query.Where(g => g.CompetencyID == competencyId.Value);

            if (gapLevel.HasValue)
                query = query.Where(g => (int)g.GapLevel == gapLevel.Value);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(g => g.Status == status);

            return await query.OrderByDescending(g => g.DateIdentified).ToListAsync();
        }

        public async Task<IEnumerable<SkillGap>> GetGapsByEmployeeAsync(int employeeId)
        {
            return await _context.SkillGaps
                .Include(g => g.Competency)
                .Include(g => g.TrainingCourse)
                .Include(g => g.ClosedBy)
                .Where(g => g.EmployeeID == employeeId)
                .OrderByDescending(g => g.DateIdentified)
                .ToListAsync();
        }

        public async Task<IEnumerable<SkillGap>> GetEscalatedGapsAsync()
        {
            var cutoff = DateTime.UtcNow.AddDays(-90);
            return await _context.SkillGaps
                .Include(g => g.Employee)
                .Include(g => g.Competency)
                .Where(g =>
                    g.GapLevel == SkillGapLevel.High &&
                    g.Status == "Open" &&
                    g.DateIdentified <= cutoff)
                .OrderBy(g => g.DateIdentified)
                .ToListAsync();
        }

        public async Task<SkillGap?> GetByIdAsync(int id)
        {
            return await _context.SkillGaps
                .Include(g => g.Employee)
                .Include(g => g.Competency)
                .Include(g => g.TrainingCourse)
                .Include(g => g.ClosedBy)
                .FirstOrDefaultAsync(g => g.SkillGapID == id);
        }

        public async Task<SkillGap> AddAsync(SkillGap skillGap)
        {
            await _context.SkillGaps.AddAsync(skillGap);
            return skillGap;
        }

        public async Task<bool> AssignTrainingAsync(int id, int courseId)
        {
            var gap = await _context.SkillGaps.FindAsync(id);
            if (gap == null || gap.Status == "Closed") return false;

            gap.TrainingCourseID = courseId;
            gap.TrainingAssignedDate = DateTime.UtcNow;
            gap.Status = "InProgress";
            return true;
        }

        public async Task<bool> CloseGapAsync(int id, int closedByUserId, string closureNote)
        {
            var gap = await _context.SkillGaps.FindAsync(id);
            if (gap == null || gap.Status == "Closed") return false;

            gap.Status = "Closed";
            gap.ClosedDate = DateTime.UtcNow;
            gap.ClosedByUserID = closedByUserId;
            gap.ClosureNote = closureNote;
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var gap = await _context.SkillGaps.FindAsync(id);
            if (gap == null) return false;
            _context.SkillGaps.Remove(gap);
            return true;
        }

        public async Task SaveAsync() => await _context.SaveChangesAsync();
    }
}
