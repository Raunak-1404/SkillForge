using Skillforge.Domain;

namespace Skillforge.Repository
{
    public interface ISelfAssessmentRepository
    {
        Task<IEnumerable<SelfAssessment>> GetAllAsync(string status = null);
        Task<IEnumerable<SelfAssessment>> GetByEmployeeAsync(int employeeId);
        Task<SelfAssessment?> GetByIdAsync(int id);
        Task<SelfAssessment> AddAsync(SelfAssessment assessment);
        Task<bool> AcknowledgeAsync(int id, int acknowledgedByUserId);
        Task<bool> ConvertToGapAsync(int id, int acknowledgedByUserId);
        Task SaveAsync();
    }
}
