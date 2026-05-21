using Microsoft.AspNetCore.SignalR;
using Skillforge.Constants;
using Skillforge.Domain;
using Skillforge.Dto;
using Skillforge.Hubs;
using Skillforge.Repository;
using Microsoft.EntityFrameworkCore;

namespace Skillforge.Service;

/// <summary>
/// Persists notification records for every system-generated event.
/// Audit log entries are written only for events that do not already
/// log in their own service (e.g. Certification, Report).
/// After each save, a SignalR push is sent to the recipient so their
/// browser updates in real-time without a manual refresh.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly IAuditService _auditService;
    private readonly INotificationRepository _notificationRepository;
    private readonly IHubContext<SkillforgeHub> _hub;
    private readonly IUserRepository _userRepo;

    public NotificationService(
        IAuditService auditService,
        INotificationRepository notificationRepository,
        IHubContext<SkillforgeHub> hub,
        IUserRepository userRepo)
    {
        _auditService           = auditService;
        _notificationRepository = notificationRepository;
        _hub                    = hub;
        _userRepo               = userRepo;
    }

    // ── helpers ─────────────────────────────────────────────────────────────────

    private async Task SaveAsync(int userId, int? courseId, string message, string category)
    {
        await _notificationRepository.AddAsync(new Notification
        {
            UserID      = userId,
            CourseID    = courseId,
            Message     = message,
            Category    = category,
            Status      = "Unread",
            CreatedDate = DateTime.UtcNow
        });

        // Push a real-time event to the recipient's browser so it refreshes
        // without requiring a manual page reload.
        await _hub.Clients
            .Group($"user_{userId}")
            .SendAsync("notificationReceived", new { userId, category });
    }


    // ── READ ────────────────────────────────────────────────────────────────────

    public Task<List<NotificationResponseDto>> GetUnreadAsync(int userId, string? category)
        => _notificationRepository.GetUnreadAsync(userId, category);

    public Task<List<NotificationResponseDto>> GetReadAsync(int userId, string? category)
        => _notificationRepository.GetReadAsync(userId, category);

    public Task<(NotificationResponseDto? Notification, bool AlreadyRead)> MarkAsReadAsync(int notificationId, int userId)
        => _notificationRepository.MarkAsReadAsync(notificationId, userId);


    // ── ENROLLMENT ──────────────────────────────────────────────────────────────

    public Task NotifyEnrollmentConfirmedAsync(int employeeId, int courseId, string courseTitle)
        => SaveAsync(
            employeeId, courseId,
            $"You have been enrolled in '{courseTitle}'.",
            NotificationCategory.Enrollment);

    public Task NotifyTrainerNewEnrollmentAsync(int trainerId, int courseId, string courseTitle, string employeeName)
        => SaveAsync(
            trainerId, courseId,
            $"{employeeName} has enrolled in your course '{courseTitle}'.",
            NotificationCategory.Enrollment);

    public Task NotifyEnrollmentStatusUpdatedAsync(int employeeId, int courseId, string courseTitle, bool approved)
    {
        var message = approved
            ? $"Your enrollment request for '{courseTitle}' has been approved. You are now enrolled."
            : $"Your enrollment request for '{courseTitle}' has been moved to the waitlist.";
        return SaveAsync(employeeId, courseId, message, NotificationCategory.Enrollment);
    }


    // ── ASSESSMENT ──────────────────────────────────────────────────────────────

    public Task NotifyAssessmentPassedAsync(int employeeId, int courseId, string courseTitle, decimal score)
        => SaveAsync(
            employeeId, courseId,
            $"Congratulations! You passed the assessment for '{courseTitle}' with a score of {score}.",
            NotificationCategory.Assessment);

    public Task NotifyAssessmentFailedAsync(int employeeId, int courseId, string courseTitle, decimal score)
        => SaveAsync(
            employeeId, courseId,
            $"You did not pass the assessment for '{courseTitle}'. Your score was {score}. Please review the material and try again.",
            NotificationCategory.Assessment);


    // ── CERTIFICATION ────────────────────────────────────────────────────────────

    public async Task NotifyCertificationIssuedAsync(int employeeId, int certificationId)
    {
        await _auditService.LogAsync(employeeId, "CertificationIssued", $"Certification/{certificationId}");
        await SaveAsync(
            employeeId, null,
            $"Your certification (ID: {certificationId}) has been issued.",
            NotificationCategory.Certification);
    }

    public Task NotifyCertificationExpiringAsync(int employeeId, int certificationId, string courseTitle, int daysLeft)
        => SaveAsync(
            employeeId, null,
            $"Your '{courseTitle}' certification (ID: {certificationId}) expires in {daysLeft} day(s). Please renew it.",
            NotificationCategory.Certification);

    public Task NotifyCertificationExpiredAsync(int employeeId, int certificationId, string courseTitle)
        => SaveAsync(
            employeeId, null,
            $"Your '{courseTitle}' certification (ID: {certificationId}) has expired.",
            NotificationCategory.Certification);

    public Task NotifyCertificationRevokedAsync(int employeeId, int certificationId, string courseTitle)
        => SaveAsync(
            employeeId, null,
            $"Your '{courseTitle}' certification (ID: {certificationId}) has been revoked. Please contact HR for details.",
            NotificationCategory.Certification);


    // ── REPORT ──────────────────────────────────────────────────────────────────

    public async Task NotifyReportGeneratedAsync(int adminId, int reportId, string scope)
    {
        await _auditService.LogAsync(adminId, "ReportGenerated", $"Report/{reportId}/Scope/{scope}");
        await SaveAsync(
            adminId, null,
            $"Report (ID: {reportId}) for scope '{scope}' has been generated.",
            NotificationCategory.Report);
    }


    // ── SKILL GAP ────────────────────────────────────────────────────────────────

    public Task NotifySkillGapIdentifiedAsync(int employeeId, string competencyName, string gapLevel)
        => SaveAsync(
            employeeId, null,
            $"A {gapLevel} skill gap in '{competencyName}' has been identified for you. Consider enrolling in a relevant course.",
            NotificationCategory.SkillGap);


    // ── COMPLIANCE ───────────────────────────────────────────────────────────────

    public Task NotifyComplianceNonCompliantAsync(int employeeId, string courseTitle)
        => SaveAsync(
            employeeId, null,
            $"You are non-compliant for '{courseTitle}'. Your certification has expired or been revoked. Please take action.",
            NotificationCategory.Compliance);

    public Task NotifyComplianceRecordCreatedAsync(int employeeId, int certificationId, bool status)
    {
        var statusText = status ? "compliant" : "non-compliant";
        var action = status
            ? "Your compliance record has been updated. You are marked as compliant."
            : $"HR has created a compliance record for certification (ID: {certificationId}). You are currently marked as non-compliant. Please take the required training.";
        return SaveAsync(employeeId, null, action, NotificationCategory.Compliance);
    }


    // ── ATTENDANCE REQUEST ───────────────────────────────────────────────────────

    public Task NotifyAttendanceRequestReviewedAsync(int employeeId, int courseId, string courseTitle, bool approved, string? note)
    {
        var outcome = approved ? "approved" : "rejected";
        var noteText = !string.IsNullOrEmpty(note) ? $" Trainer note: {note}" : string.Empty;
        return SaveAsync(
            employeeId, courseId,
            $"Your attendance request for '{courseTitle}' was {outcome}.{noteText}",
            NotificationCategory.Enrollment);
    }


    // ── COURSE COMPLETION ────────────────────────────────────────────────────────

    public Task NotifyCourseCompletedAsync(int employeeId, int courseId, string courseTitle)
        => SaveAsync(
            employeeId, courseId,
            $"Congratulations! You have completed '{courseTitle}'. Your certificate is now available for download.",
            NotificationCategory.Certification);

    public Task NotifyManagerTeamMemberCompletedAsync(int managerId, string employeeName, int courseId, string courseTitle)
        => SaveAsync(
            managerId, courseId,
            $"{employeeName} has completed the course '{courseTitle}'.",
            NotificationCategory.Team);


    // ── AUDIT ────────────────────────────────────────────────────────────────────

    public Task NotifyAuditCompletedAsync(int hrId, int auditId, string scope)
        => SaveAsync(
            hrId, null,
            $"Audit (ID: {auditId}) for scope '{scope}' has been recorded successfully.",
            NotificationCategory.Audit);


    // ── TRAINER NOTIFICATIONS ─────────────────────────────────────────────────

    public Task NotifyTrainerAssessmentSubmittedAsync(int trainerId, int courseId, string courseTitle, string employeeName)
        => SaveAsync(
            trainerId, courseId,
            $"{employeeName} has submitted an assessment for '{courseTitle}'. Please review their result.",
            NotificationCategory.Assessment);

    public Task NotifyTrainerAttendanceRequestAsync(int trainerId, int courseId, string courseTitle, string employeeName)
        => SaveAsync(
            trainerId, courseId,
            $"{employeeName} has raised an attendance request for '{courseTitle}'.",
            NotificationCategory.Enrollment);

    public Task NotifyAttendanceMarkedAsync(int employeeId, int courseId, string courseTitle, string status)
        => SaveAsync(
            employeeId, courseId,
            $"Your attendance for '{courseTitle}' has been marked as {status}.",
            NotificationCategory.Enrollment);

    public Task NotifyAssessmentCreatedAsync(int employeeId, int courseId, string courseTitle, string assessmentType)
        => SaveAsync(
            employeeId, courseId,
            $"A new {assessmentType} assessment has been added to '{courseTitle}'. Complete it to progress.",
            NotificationCategory.Assessment);

    public Task NotifySkillGapTrainingAssignedAsync(int employeeId, int courseId, string courseTitle, string competencyName)
        => SaveAsync(
            employeeId, courseId,
            $"A training course '{courseTitle}' has been assigned to address your skill gap in '{competencyName}'.",
            NotificationCategory.SkillGap);

    public Task NotifySkillGapClosedAsync(int employeeId, string competencyName, string? closureNote)
    {
        var noteText = !string.IsNullOrEmpty(closureNote) ? $" Note: {closureNote}" : string.Empty;
        return SaveAsync(
            employeeId, null,
            $"Your skill gap in '{competencyName}' has been closed.{noteText}",
            NotificationCategory.SkillGap);
    }

    public Task NotifySelfAssessmentAcknowledgedAsync(int employeeId, string competencyName)
        => SaveAsync(
            employeeId, null,
            $"Your self-assessment for '{competencyName}' has been acknowledged.",
            NotificationCategory.Compliance);


    // ── PROFILE UPDATE REQUEST ────────────────────────────────────────────────

    public async Task NotifyAdminProfileUpdateRequestedAsync(int requestingUserId)
    {
        var requestingUser = await _userRepo.GetUserByIdAsync(requestingUserId);
        var userName = requestingUser?.Name ?? $"User #{requestingUserId}";

        var admins = await _userRepo.GetAllUsersAsync();
        var adminList = admins.Where(u => u.Role == UserRole.Admin && u.Status);

        var tasks = adminList.Select(admin =>
            SaveAsync(admin.UserID, null,
                $"{userName} has submitted a profile update request awaiting your approval.",
                NotificationCategory.Audit));

        await Task.WhenAll(tasks);
    }

    public Task NotifyProfileUpdateReviewedAsync(int userId, bool approved, string? adminNote)
    {
        var noteText = !string.IsNullOrEmpty(adminNote) ? $" Admin note: {adminNote}" : string.Empty;
        var message = approved
            ? $"Your profile update request has been approved. Your details have been updated."
            : $"Your profile update request has been rejected.{noteText}";
        return SaveAsync(userId, null, message, NotificationCategory.Audit);
    }


    // ── ROLE BROADCASTS (no DB record) ───────────────────────────────────────

    public async Task BroadcastDataChangedAsync(string entity, params string[] roles)
    {
        var tasks = roles.Select(role =>
            _hub.Clients
                .Group($"role_{role}")
                .SendAsync("dataChanged", new { entity }));
        await Task.WhenAll(tasks);
    }
}
