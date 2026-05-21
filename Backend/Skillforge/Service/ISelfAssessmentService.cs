using Skillforge.Dto;

namespace Skillforge.Service
{
    public interface ISelfAssessmentService
    {
        Task<List<SelfAssessmentResponseDto>> GetAllAsync(string status = null);
        Task<List<SelfAssessmentResponseDto>> GetByEmployeeAsync(int employeeId);
        Task<SelfAssessmentResponseDto> CreateAsync(int employeeId, CreateSelfAssessmentDto dto);
        Task<SelfAssessmentResponseDto> AcknowledgeAsync(int id, int acknowledgedByUserId);
        Task<(SelfAssessmentResponseDto SelfAssessment, SkillGapResponseDto CreatedGap)> ConvertToGapAsync(int id, int acknowledgedByUserId);
    }
}
