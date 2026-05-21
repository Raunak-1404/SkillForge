using Skillforge.Dto;

namespace Skillforge.Service;

/// <summary>
/// Defines every system-generated notification the application can produce.
/// Organised by feature area: Enrollment → Assessment → Certification → Report → SkillGap → Compliance → Audit.
/// </summary>
public interface INotificationService
{
    // ── READ / WRITE ─────────────────────────────────────────────────────────────

    /// <summary>Returns all unread notifications for the given user, optionally filtered by category.</summary>
    Task<List<NotificationResponseDto>> GetUnreadAsync(int userId, string? category);

    /// <summary>Returns all read notifications for the given user, optionally filtered by category.</summary>
    Task<List<NotificationResponseDto>> GetReadAsync(int userId, string? category);

    /// <summary>
    /// Marks a notification as Read.
    /// Returns (null, false)  → not found or wrong owner.
    /// Returns (dto,  true)   → was already Read.
    /// Returns (dto,  false)  → just marked as Read.
    /// </summary>
    Task<(NotificationResponseDto? Notification, bool AlreadyRead)> MarkAsReadAsync(int notificationId, int userId);


    // ── ENROLLMENT ──────────────────────────────────────────────────────────────

    /// <summary>Notifies the employee that they have been enrolled in a course.</summary>
    Task NotifyEnrollmentConfirmedAsync(int employeeId, int courseId, string courseTitle);

    /// <summary>Notifies the trainer that a new student has enrolled in their course.</summary>
    Task NotifyTrainerNewEnrollmentAsync(int trainerId, int courseId, string courseTitle, string employeeName);

    /// <summary>Notifies the employee that the trainer has approved or waitlisted their enrollment.</summary>
    Task NotifyEnrollmentStatusUpdatedAsync(int employeeId, int courseId, string courseTitle, bool approved);


    // ── ASSESSMENT ──────────────────────────────────────────────────────────────

    /// <summary>Notifies the employee that they passed an assessment.</summary>
    Task NotifyAssessmentPassedAsync(int employeeId, int courseId, string courseTitle, decimal score);

    /// <summary>Notifies the employee that they failed an assessment.</summary>
    Task NotifyAssessmentFailedAsync(int employeeId, int courseId, string courseTitle, decimal score);


    // ── CERTIFICATION ────────────────────────────────────────────────────────────

    /// <summary>Notifies the employee that their certification has been issued.</summary>
    Task NotifyCertificationIssuedAsync(int employeeId, int certificationId);

    /// <summary>Notifies the employee that their certification is expiring soon (e.g. in 7 days).</summary>
    Task NotifyCertificationExpiringAsync(int employeeId, int certificationId, string courseTitle, int daysLeft);

    /// <summary>Notifies the employee that their certification has expired.</summary>
    Task NotifyCertificationExpiredAsync(int employeeId, int certificationId, string courseTitle);

    /// <summary>Notifies the employee that their certification has been revoked.</summary>
    Task NotifyCertificationRevokedAsync(int employeeId, int certificationId, string courseTitle);


    // ── REPORT ──────────────────────────────────────────────────────────────────

    /// <summary>Notifies the admin that a report (scheduled or manual) has been generated.</summary>
    Task NotifyReportGeneratedAsync(int adminId, int reportId, string scope);


    // ── SKILL GAP ────────────────────────────────────────────────────────────────

    /// <summary>Notifies the employee that a new skill gap has been identified for them.</summary>
    Task NotifySkillGapIdentifiedAsync(int employeeId, string competencyName, string gapLevel);


    // ── COMPLIANCE ───────────────────────────────────────────────────────────────

    /// <summary>Notifies the employee that they are non-compliant due to an expired/revoked certification.</summary>
    Task NotifyComplianceNonCompliantAsync(int employeeId, string courseTitle);

    /// <summary>Notifies the employee that HR has created a compliance record for them.</summary>
    Task NotifyComplianceRecordCreatedAsync(int employeeId, int certificationId, bool status);


    // ── ATTENDANCE REQUEST ───────────────────────────────────────────────────────

    /// <summary>Notifies the employee that their attendance request was approved or rejected.</summary>
    Task NotifyAttendanceRequestReviewedAsync(int employeeId, int courseId, string courseTitle, bool approved, string? note);


    // ── COURSE COMPLETION ────────────────────────────────────────────────────────

    /// <summary>Notifies the employee that they have completed all modules and their certificate is ready.</summary>
    Task NotifyCourseCompletedAsync(int employeeId, int courseId, string courseTitle);

    /// <summary>Notifies a team manager that one of their team members has completed a course.</summary>
    Task NotifyManagerTeamMemberCompletedAsync(int managerId, string employeeName, int courseId, string courseTitle);


    // ── AUDIT ────────────────────────────────────────────────────────────────────

    /// <summary>Notifies the HR user that an audit they performed has been recorded.</summary>
    Task NotifyAuditCompletedAsync(int hrId, int auditId, string scope);


    // ── TRAINER NOTIFICATIONS ─────────────────────────────────────────────────

    /// <summary>Notifies the trainer that an employee self-submitted an assessment for their course.</summary>
    Task NotifyTrainerAssessmentSubmittedAsync(int trainerId, int courseId, string courseTitle, string employeeName);

    /// <summary>Notifies the trainer that an employee has raised an attendance request for their course.</summary>
    Task NotifyTrainerAttendanceRequestAsync(int trainerId, int courseId, string courseTitle, string employeeName);

    /// <summary>Notifies the employee that the trainer has marked their attendance.</summary>
    Task NotifyAttendanceMarkedAsync(int employeeId, int courseId, string courseTitle, string status);

    /// <summary>Notifies an enrolled employee that a new assessment has been added to their course.</summary>
    Task NotifyAssessmentCreatedAsync(int employeeId, int courseId, string courseTitle, string assessmentType);

    /// <summary>Notifies the employee that a training course has been assigned to address their skill gap.</summary>
    Task NotifySkillGapTrainingAssignedAsync(int employeeId, int courseId, string courseTitle, string competencyName);

    /// <summary>Notifies the employee that their skill gap has been closed.</summary>
    Task NotifySkillGapClosedAsync(int employeeId, string competencyName, string? closureNote);

    /// <summary>Notifies the employee that their self-assessment has been acknowledged.</summary>
    Task NotifySelfAssessmentAcknowledgedAsync(int employeeId, string competencyName);


    // ── PROFILE UPDATE REQUEST ────────────────────────────────────────────────

    /// <summary>Notifies all admins that a user has submitted a profile update request.</summary>
    Task NotifyAdminProfileUpdateRequestedAsync(int requestingUserId);

    /// <summary>Notifies the user that their profile update request was approved or rejected.</summary>
    Task NotifyProfileUpdateReviewedAsync(int userId, bool approved, string? adminNote);


    // ── ROLE BROADCASTS (no DB record) ───────────────────────────────────────

    /// <summary>
    /// Pushes a dataChanged event to all users belonging to the specified roles.
    /// No notification record is persisted — this is a lightweight UI refresh signal.
    /// </summary>
    Task BroadcastDataChangedAsync(string entity, params string[] roles);
}
