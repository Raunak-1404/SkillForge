using Skillforge.Dto;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Skillforge.Service
{
    public interface ISkillGapService
    {
        Task<List<SkillGapResponseDto>> GetFilteredGapsAsync(
            DateTime? startDate,
            DateTime? endDate,
            int? employeeId,
            int? competencyId,
            int? gapLevel,
            string status = null);

        Task<List<SkillGapResponseDto>> GetGapsByEmployeeAsync(int employeeId);
        Task<List<SkillGapResponseDto>> GetEscalatedGapsAsync();
        Task<SkillGapResponseDto> CreateSkillGapAsync(CreateSkillGapDto dto);
        Task<SkillGapResponseDto> AssignTrainingAsync(int gapId, AssignTrainingToGapDto dto);
        Task<SkillGapResponseDto> CloseGapAsync(int gapId, int closedByUserId, CloseSkillGapDto dto);
        Task<bool> DeleteSkillGapAsync(int id);
    }
}
