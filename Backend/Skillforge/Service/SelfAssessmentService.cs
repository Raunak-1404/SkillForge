using Skillforge.Domain;
using Skillforge.Dto;
using Skillforge.Repository;

namespace Skillforge.Service
{
    public class SelfAssessmentService : ISelfAssessmentService
    {
        private readonly ISelfAssessmentRepository _repository;
        private readonly IUserRepository _userRepository;
        private readonly ICompetencyRepository _competencyRepository;
        private readonly ISkillGapRepository _skillGapRepository;
        private readonly INotificationService _notificationService;

        public SelfAssessmentService(
            ISelfAssessmentRepository repository,
            IUserRepository userRepository,
            ICompetencyRepository competencyRepository,
            ISkillGapRepository skillGapRepository,
            INotificationService notificationService)
        {
            _repository            = repository;
            _userRepository        = userRepository;
            _competencyRepository  = competencyRepository;
            _skillGapRepository    = skillGapRepository;
            _notificationService   = notificationService;
        }

        private static SelfAssessmentResponseDto ToDto(SelfAssessment sa) => new SelfAssessmentResponseDto
        {
            SelfAssessmentID   = sa.SelfAssessmentID,
            EmployeeId         = sa.EmployeeID,
            EmployeeName       = sa.Employee?.Name ?? "N/A",
            CompetencyId       = sa.CompetencyID,
            CompetencyName     = sa.Competency?.Name ?? "N/A",
            SelfRatedLevel     = sa.SelfRatedLevel.ToString(),
            Notes              = sa.Notes,
            DateAssessed       = sa.DateAssessed,
            Status             = sa.Status,
            AcknowledgedByName = sa.AcknowledgedBy?.Name,
            AcknowledgedDate   = sa.AcknowledgedDate
        };

        public async Task<List<SelfAssessmentResponseDto>> GetAllAsync(string status = null)
        {
            var list = await _repository.GetAllAsync(status);
            return list.Select(ToDto).ToList();
        }

        public async Task<List<SelfAssessmentResponseDto>> GetByEmployeeAsync(int employeeId)
        {
            var list = await _repository.GetByEmployeeAsync(employeeId);
            return list.Select(ToDto).ToList();
        }

        public async Task<SelfAssessmentResponseDto> CreateAsync(int employeeId, CreateSelfAssessmentDto dto)
        {
            if (dto.CompetencyId <= 0)
                throw new ArgumentException("Valid competency ID is required.");
            if (dto.DateAssessed > DateTime.UtcNow.Date.AddDays(1))
                throw new ArgumentException("Assessment date cannot be in the future.");

            var competency = await _competencyRepository.GetByIdAsync(dto.CompetencyId)
                ?? throw new KeyNotFoundException("Competency not found.");

            var employee = await _userRepository.GetUserByIdAsync(employeeId)
                ?? throw new KeyNotFoundException("Employee not found.");

            var sa = new SelfAssessment
            {
                EmployeeID     = employeeId,
                CompetencyID   = dto.CompetencyId,
                SelfRatedLevel = dto.SelfRatedLevel,
                Notes          = dto.Notes,
                DateAssessed   = dto.DateAssessed,
                Status         = "Pending"
            };
            await _repository.AddAsync(sa);
            await _repository.SaveAsync();

            // Alert managers/HR/Admin that a new self-assessment is pending review
            await _notificationService.BroadcastDataChangedAsync("SelfAssessment", "Manager", "HR", "Admin");

            // Reload with nav props for response
            sa.Employee   = employee;
            sa.Competency = competency;
            return ToDto(sa);
        }

        public async Task<SelfAssessmentResponseDto> AcknowledgeAsync(int id, int acknowledgedByUserId)
        {
            bool updated = await _repository.AcknowledgeAsync(id, acknowledgedByUserId);
            if (!updated)
                throw new KeyNotFoundException("Self-assessment not found or not in Pending status.");

            await _repository.SaveAsync();
            var sa = await _repository.GetByIdAsync(id);

            if (sa != null)
            {
                await _notificationService.NotifySelfAssessmentAcknowledgedAsync(
                    sa.EmployeeID,
                    sa.Competency?.Name ?? string.Empty);
            }

            return ToDto(sa!);
        }

        public async Task<(SelfAssessmentResponseDto SelfAssessment, SkillGapResponseDto CreatedGap)> ConvertToGapAsync(int id, int acknowledgedByUserId)
        {
            var sa = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("Self-assessment not found.");

            if (sa.Status == "ConvertedToGap")
                throw new InvalidOperationException("Self-assessment already converted to a gap.");

            bool updated = await _repository.ConvertToGapAsync(id, acknowledgedByUserId);
            if (!updated)
                throw new InvalidOperationException("Could not convert self-assessment.");

            // Create the SkillGap — use SelfRatedLevel as gapLevel heuristic:
            // Beginner → High gap, Intermediate → Medium, Advanced → Low
            var gapLevel = sa.SelfRatedLevel switch
            {
                CompetencyLevel.Beginner     => SkillGapLevel.High,
                CompetencyLevel.Intermediate => SkillGapLevel.Medium,
                CompetencyLevel.Advanced     => SkillGapLevel.Low,
                _                            => SkillGapLevel.Medium
            };

            var skillGap = new SkillGap
            {
                EmployeeID     = sa.EmployeeID,
                CompetencyID   = sa.CompetencyID,
                GapLevel       = gapLevel,
                DateIdentified = DateTime.UtcNow,
                Status         = "Open"
            };
            await _skillGapRepository.AddAsync(skillGap);
            await _repository.SaveAsync();

            await _notificationService.NotifySkillGapIdentifiedAsync(
                sa.EmployeeID,
                sa.Competency?.Name ?? string.Empty,
                gapLevel.ToString());

            var employee = sa.Employee;
            var gapDto = new SkillGapResponseDto
            {
                SkillGapID     = skillGap.SkillGapID,
                EmployeeId     = skillGap.EmployeeID,
                EmployeeName   = employee?.Name ?? "N/A",
                CompetencyName = sa.Competency?.Name ?? "N/A",
                GapLevel       = gapLevel.ToString(),
                DateIdentified = skillGap.DateIdentified,
                Status         = skillGap.Status,
                IsEscalated    = false
            };

            return (ToDto(sa), gapDto);
        }
    }
}
