using Microsoft.EntityFrameworkCore;
using Skillforge.Data;
using Skillforge.Domain;

namespace Skillforge.Repository
{
    public class SelfAssessmentRepository : ISelfAssessmentRepository
    {
        private readonly SkillForgeDB _context;

        public SelfAssessmentRepository(SkillForgeDB context)
        {
            _context = context;
        }

        public async Task<IEnumerable<SelfAssessment>> GetAllAsync(string status = null)
        {
            var query = _context.SelfAssessments
                .Include(sa => sa.Employee)
                .Include(sa => sa.Competency)
                .Include(sa => sa.AcknowledgedBy)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(sa => sa.Status == status);

            return await query.OrderByDescending(sa => sa.DateAssessed).ToListAsync();
        }

        public async Task<IEnumerable<SelfAssessment>> GetByEmployeeAsync(int employeeId)
        {
            return await _context.SelfAssessments
                .Include(sa => sa.Competency)
                .Include(sa => sa.AcknowledgedBy)
                .Where(sa => sa.EmployeeID == employeeId)
                .OrderByDescending(sa => sa.DateAssessed)
                .ToListAsync();
        }

        public async Task<SelfAssessment?> GetByIdAsync(int id)
        {
            return await _context.SelfAssessments
                .Include(sa => sa.Employee)
                .Include(sa => sa.Competency)
                .Include(sa => sa.AcknowledgedBy)
                .FirstOrDefaultAsync(sa => sa.SelfAssessmentID == id);
        }

        public async Task<SelfAssessment> AddAsync(SelfAssessment assessment)
        {
            await _context.SelfAssessments.AddAsync(assessment);
            return assessment;
        }

        public async Task<bool> AcknowledgeAsync(int id, int acknowledgedByUserId)
        {
            var sa = await _context.SelfAssessments.FindAsync(id);
            if (sa == null || sa.Status != "Pending") return false;

            sa.Status = "Acknowledged";
            sa.AcknowledgedByUserID = acknowledgedByUserId;
            sa.AcknowledgedDate = DateTime.UtcNow;
            return true;
        }

        public async Task<bool> ConvertToGapAsync(int id, int acknowledgedByUserId)
        {
            var sa = await _context.SelfAssessments.FindAsync(id);
            if (sa == null || sa.Status == "ConvertedToGap") return false;

            sa.Status = "ConvertedToGap";
            sa.AcknowledgedByUserID = acknowledgedByUserId;
            sa.AcknowledgedDate = DateTime.UtcNow;
            return true;
        }

        public async Task SaveAsync() => await _context.SaveChangesAsync();
    }
}
