import { Component, inject, OnInit, OnDestroy, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { CourseService } from '../../core/services/course.service';
import { NotificationService } from '../../core/services/notification.service';
import { CertificationService } from '../../core/services/certification.service';
import { EnrollmentService } from '../../core/services/enrollment.service';
import { AssessmentService } from '../../core/services/assessment.service';
import { ComplianceService } from '../../core/services/compliance.service';
import { UserService } from '../../core/services/user.service';
import { TeamService } from '../../core/services/team.service';
import { SkillGapService } from '../../core/services/skill-gap.service';
import { SignalRService } from '../../core/services/signalr.service';
import { ProfileUpdateRequestService } from '../../core/services/profile-update-request.service';
import { SharedModule } from '../../shared/shared.module';
import { EnrollmentResponse, EmployeeAssessment, Team, ProfileUpdateRequest } from '../../core/models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [SharedModule, RouterLink],
  templateUrl: './dashboard.html',
})
export class DashboardComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  private courses = inject(CourseService);
  private notifications = inject(NotificationService);
  private certifications = inject(CertificationService);
  private enrollmentSvc = inject(EnrollmentService);
  private assessmentSvc = inject(AssessmentService);
  private compliance = inject(ComplianceService);
  private userSvc = inject(UserService);
  private teamSvc = inject(TeamService);
  private skillGapSvc = inject(SkillGapService);
  private profileRequestSvc = inject(ProfileUpdateRequestService);
  private signalR = inject(SignalRService);
  private signalRSub?: Subscription;

  readonly role = this.auth.userRole;
  readonly userName = signal<string>('');

  courseCount      = signal(0);
  notifCount       = signal(0);
  certTotal        = signal(0);           // Employee: own certs | HR/Admin: org-wide
  pendingReviews   = signal(0);           // Trainer: pending assessment submissions
  myEnrolled       = signal(0);           // Employee: active enrolled count
  completionRate   = signal<string | number>('—');
  complianceTrend  = signal('Team average');
  loading          = signal(true);

  // Manager-specific KPIs
  totalTeams            = signal(0);
  teamComplianceRate    = signal<string | number>('—');
  teamComplianceTrend   = signal('');
  teamTrainingProgress  = signal<string | number>('—');
  teamTrainingTrend     = signal('');

  // Admin-specific KPIs
  adminTotalUsers         = signal(0);
  adminPendingRequests    = signal(0);
  adminComplianceTrend    = signal('');
  adminProfileRequests    = signal<ProfileUpdateRequest[]>([]);

  // HR-specific KPIs
  hrNonCompliant        = signal(0);
  hrNonCompliantTrend   = signal('');
  hrExpiringCerts       = signal(0);
  hrExpiringTrend       = signal('');
  hrOpenGaps            = signal(0);
  hrGapsTrend           = signal('');

  upcomingEvents = signal<{
    id: string;
    date: string;
    course: string;
    label: 'Assessment' | 'Start Module' | 'Course Completion' | 'Enrolled' | 'Attendance Request' | 'Enrollment Approval' | 'Pending Review' | 'Overdue' | 'Non-Compliant' | 'Expiring Cert' | 'Skill Gap' | 'Escalated';
    detail: string;
    link: string;
  }[]>([]);

  ngOnInit() {
    const role = this.role();

    this.userSvc.getMe().subscribe({
      next: (user) => this.userName.set(user.userName ?? ''),
      error: () => {}
    });

    this.courses.getAll().subscribe({
      next: (data) => { this.courseCount.set(data.filter(c => c.status).length); if (role !== 'Trainer' && role !== 'Manager' && role !== 'HR') this.loading.set(false); },
      error: () => { if (role !== 'Trainer' && role !== 'Manager' && role !== 'HR') this.loading.set(false); }
    });

    this.notifications.getAll().subscribe({
      next: (data: any[]) => this.notifCount.set(data.length),
      error: () => {}
    });

    if (role === 'Employee') {
      // Employee: show only their own certifications
      this.certifications.getMy().subscribe({
        next: (data) => this.certTotal.set(data.length),
        error: () => {}
      });
      this.enrollmentSvc.getAll().subscribe({
        next: (data) => this.myEnrolled.set(data.filter(e => e.status === 'Enrolled').length),
        error: () => {}
      });
    } else if (role === 'Trainer') {
      // Trainer: show pending assessment reviews — no cert card
      this.assessmentSvc.getPendingResults().subscribe({
        next: (data) => this.pendingReviews.set(data.length),
        error: () => {}
      });
    } else if (role === 'Manager') {
      // Manager: team-specific KPIs computed from teams + enrollments
      let teams: Team[] = [];
      let allEnrollments: EnrollmentResponse[] = [];
      let teamsDone = false, enrollsDone = false;

      const computeManagerStats = () => {
        if (!teamsDone || !enrollsDone) return;
        this.loading.set(false);
        this.totalTeams.set(teams.length);

        let totalSlots = 0, completedSlots = 0, inProgressSlots = 0;
        for (const team of teams) {
          const memberIds    = new Set(team.members.map(m => m.employeeId));
          const assignedIds  = new Set(team.assignedCourses.map(ac => ac.courseId));
          if (memberIds.size === 0 || assignedIds.size === 0) continue;

          const teamEnrolls = allEnrollments.filter(
            e => memberIds.has(e.employeeId) && assignedIds.has(e.courseId)
          );
          totalSlots      += memberIds.size * assignedIds.size;
          completedSlots  += teamEnrolls.filter(e => e.status === 'Completed').length;
          inProgressSlots += teamEnrolls.filter(e => e.status === 'Enrolled').length;
        }

        const compRate = totalSlots > 0 ? Math.round(completedSlots / totalSlots * 100) : 0;
        const progRate = (completedSlots + inProgressSlots) > 0
          ? Math.round(completedSlots / (completedSlots + inProgressSlots) * 100) : 0;

        this.teamComplianceRate.set(`${compRate}%`);
        this.teamComplianceTrend.set(totalSlots > 0
          ? `${completedSlots} of ${totalSlots} slots completed`
          : 'No courses assigned yet');
        this.teamTrainingProgress.set(`${progRate}%`);
        this.teamTrainingTrend.set(inProgressSlots > 0 || completedSlots > 0
          ? `${inProgressSlots} in progress · ${completedSlots} completed`
          : 'No active training');
      };

      this.teamSvc.getMyTeams().subscribe({
        next: data => { teams = data; teamsDone = true; computeManagerStats(); },
        error: () => { teamsDone = true; computeManagerStats(); }
      });

      this.enrollmentSvc.getAll().subscribe({
        next: data => { allEnrollments = data; enrollsDone = true; computeManagerStats(); },
        error: () => { enrollsDone = true; computeManagerStats(); }
      });

    } else if (role === 'HR') {
      // HR: three parallel calls — compliance summary, all certs, open skill gaps
      let compDone = false, certsDone = false, gapsDone = false;
      const hrDone = () => { if (compDone && certsDone && gapsDone) this.loading.set(false); };

      this.compliance.getComplianceSummary().subscribe({
        next: (summary) => {
          this.hrNonCompliant.set(summary.nonCompliantCount);
          this.hrNonCompliantTrend.set(
            summary.totalEmployees > 0
              ? `${summary.compliantCount} of ${summary.totalEmployees} compliant`
              : 'No employees yet'
          );
          // Also keep completionRate for the org compliance card used by admin
          this.completionRate.set(`${Math.round(summary.complianceRate)}%`);
          compDone = true; hrDone();
        },
        error: () => { compDone = true; hrDone(); }
      });

      this.certifications.getAll().subscribe({
        next: (data) => {
          const now = new Date();
          const in30 = new Date(now.getTime() + 30 * 86_400_000);
          const expiring = data.filter(c => {
            if (!c.expiryDate) return false;
            const exp = new Date(c.expiryDate);
            return exp > now && exp <= in30;
          });
          this.hrExpiringCerts.set(expiring.length);
          this.hrExpiringTrend.set(
            expiring.length > 0
              ? `Earliest: ${new Date(expiring.sort((a, b) => new Date(a.expiryDate).getTime() - new Date(b.expiryDate).getTime())[0].expiryDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' })}`
              : 'All certifications current'
          );
          this.certTotal.set(data.length);
          certsDone = true; hrDone();
        },
        error: () => { certsDone = true; hrDone(); }
      });

      this.skillGapSvc.getAll({ status: 'Open' }).subscribe({
        next: (data) => {
          this.hrOpenGaps.set(data.length);
          const unassigned = data.filter(g => !g.trainingCourseName).length;
          this.hrGapsTrend.set(
            unassigned > 0
              ? `${unassigned} without training assigned`
              : data.length > 0 ? 'All gaps have training' : 'No open gaps'
          );
          gapsDone = true; hrDone();
        },
        error: () => { gapsDone = true; hrDone(); }
      });

    } else {
      // Admin: total users + pending profile requests + org compliance
      let usersDone = false, reqsDone = false, compDone = false;
      const adminDone = () => { if (usersDone && reqsDone && compDone) this.loading.set(false); };

      this.userSvc.getAll().subscribe({
        next: data => {
          this.adminTotalUsers.set(data.filter(u => u.status).length);
          usersDone = true; adminDone();
        },
        error: () => { usersDone = true; adminDone(); }
      });

      this.profileRequestSvc.getPending().subscribe({
        next: data => {
          this.adminPendingRequests.set(data.length);
          this.adminProfileRequests.set(data);
          reqsDone = true; adminDone();
        },
        error: () => { reqsDone = true; adminDone(); }
      });

      this.compliance.getComplianceSummary().subscribe({
        next: summary => {
          this.completionRate.set(`${Math.round(summary.complianceRate)}%`);
          this.adminComplianceTrend.set(
            summary.totalEmployees > 0
              ? `${summary.compliantCount} of ${summary.totalEmployees} compliant`
              : 'No employees yet'
          );
          compDone = true; adminDone();
        },
        error: () => { compDone = true; adminDone(); }
      });
    }

    // Build upcoming events from enrollments + assessments (employee) or enrollments only (others)
    if (this.isEmployee) {
      let enrollments: EnrollmentResponse[] = [];
      let assessments: EmployeeAssessment[] = [];
      let enrollDone = false, assessDone = false;

      const merge = () => {
        if (!enrollDone || !assessDone) return;
        const events: { id: string; date: string; course: string; label: 'Assessment' | 'Start Module' | 'Course Completion' | 'Enrolled'; detail: string; link: string }[] = [];

        // Pending assessments first
        assessments.filter(a => !a.isDone).forEach(a => {
          events.push({
            id:     `a-${a.assessmentId}`,
            date:   new Date(a.date).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
            course: a.courseName,
            label:  'Assessment' as const,
            detail: `${a.type} · Max ${a.maxScore}`,
            link:   '/assessments',
          });
        });

        // Enrolled courses — suggest starting a module
        enrollments.filter(e => e.status === 'Enrolled').forEach(e => {
          events.push({
            id:     `e-${e.enrollmentId}`,
            date:   new Date(e.enrollmentDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
            course: e.courseName,
            label:  'Start Module' as const,
            detail: 'Continue your learning',
            link:   '/catalog',
          });
        });

        // Near-completed / Completed courses
        enrollments.filter(e => e.status === 'Completed').forEach(e => {
          events.push({
            id:     `c-${e.enrollmentId}`,
            date:   new Date(e.enrollmentDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
            course: e.courseName,
            label:  'Course Completion' as const,
            detail: 'Completed',
            link:   '/enrollment',
          });
        });

        this.upcomingEvents.set(events);
      };

      this.enrollmentSvc.getAll().subscribe({
        next: (data) => { enrollments = data; enrollDone = true; merge(); },
        error: () => { enrollDone = true; merge(); }
      });

      this.assessmentSvc.getMyAssessments().subscribe({
        next: (data) => { assessments = data; assessDone = true; merge(); },
        error: () => { assessDone = true; merge(); }
      });

    } else if (this.isTrainer) {
      this.refreshTrainerEvents(true);
    } else if (this.isManager) {
      // Manager events: built after both teams + enrollments are loaded
      // Reuse the same two calls already fired in the stats block above
      let teams: Team[] = [];
      let allEnrollments: EnrollmentResponse[] = [];
      let teamsDone = false, enrollsDone = false;

      const buildManagerEvents = () => {
        if (!teamsDone || !enrollsDone) return;

        type EvLabel = 'Assessment' | 'Start Module' | 'Course Completion' | 'Enrolled' | 'Attendance Request' | 'Enrollment Approval' | 'Pending Review' | 'Overdue';
        const events: { id: string; date: string; course: string; label: EvLabel; detail: string; link: string }[] = [];

        for (const team of teams) {
          const memberIds   = new Set(team.members.map(m => m.employeeId));
          const assignedIds = new Set(team.assignedCourses.map(ac => ac.courseId));

          for (const e of allEnrollments) {
            if (!memberIds.has(e.employeeId)) continue;

            // Waitlisted team member — needs approval
            if (assignedIds.has(e.courseId) && e.status === 'Waitlist') {
              events.push({
                id:     `wl-${e.enrollmentId}`,
                date:   new Date(e.enrollmentDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
                course: e.courseName,
                label:  'Enrollment Approval',
                detail: `${e.employeeName} · ${team.name}`,
                link:   '/enrollment',
              });
            }

            // Newly enrolled in a team-assigned course (recent — within 7 days)
            if (assignedIds.has(e.courseId) && e.status === 'Enrolled') {
              const enrolledDaysAgo = (Date.now() - new Date(e.enrollmentDate).getTime()) / 86_400_000;
              if (enrolledDaysAgo <= 7) {
                events.push({
                  id:     `ne-${e.enrollmentId}`,
                  date:   new Date(e.enrollmentDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
                  course: e.courseName,
                  label:  'Enrolled',
                  detail: `${e.employeeName} · ${team.name}`,
                  link:   '/teams',
                });
              }
            }
          }

          // Team members with no enrollment in any assigned course — needs attention
          for (const m of team.members) {
            for (const ac of team.assignedCourses) {
              const memberEnroll = allEnrollments.find(
                e => e.employeeId === m.employeeId && e.courseId === ac.courseId
              );
              if (!memberEnroll) {
                events.push({
                  id:     `nm-${team.teamId}-${m.employeeId}-${ac.courseId}`,
                  date:   '—',
                  course: ac.courseName,
                  label:  'Pending Review',
                  detail: `${m.employeeName} not enrolled · ${team.name}`,
                  link:   '/teams',
                });
              } else if (memberEnroll.status !== 'Completed' && ac.deadline) {
                // Overdue: enrolled/waitlisted but past deadline
                const deadlineDate = new Date(ac.deadline);
                if (deadlineDate < new Date()) {
                  events.push({
                    id:     `od-${team.teamId}-${m.employeeId}-${ac.courseId}`,
                    date:   deadlineDate.toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
                    course: ac.courseName,
                    label:  'Overdue',
                    detail: `${m.employeeName} past deadline · ${team.name}`,
                    link:   '/teams',
                  });
                }
              }
            }
          }
        }

        // Priority: Overdue → Approval → Enrolled recently → Not enrolled — cap at 10
        const sorted = [
          ...events.filter(e => e.label === 'Overdue'),
          ...events.filter(e => e.label === 'Enrollment Approval'),
          ...events.filter(e => e.label === 'Enrolled'),
          ...events.filter(e => e.label === 'Pending Review'),
        ].slice(0, 10);

        this.upcomingEvents.set(sorted);
      };

      this.teamSvc.getMyTeams().subscribe({
        next: data => { teams = data; teamsDone = true; buildManagerEvents(); },
        error: () => { teamsDone = true; buildManagerEvents(); }
      });

      this.enrollmentSvc.getAll().subscribe({
        next: data => { allEnrollments = data; enrollsDone = true; buildManagerEvents(); },
        error: () => { enrollsDone = true; buildManagerEvents(); }
      });

    } else if (this.isHR) {
      // HR: non-compliant employees + expiring certs + escalated/unassigned gaps
      type HrEvLabel = 'Non-Compliant' | 'Expiring Cert' | 'Skill Gap' | 'Escalated';
      type HrEv = { id: string; date: string; course: string; label: HrEvLabel; detail: string; link: string };

      let compEv: HrEv[] = [], certEv: HrEv[] = [], gapEv: HrEv[] = [];
      let cDone = false, certsDone2 = false, gDone = false;

      const mergeHrEvents = () => {
        if (!cDone || !certsDone2 || !gDone) return;
        // Priority: Non-Compliant → Expiring Cert → Escalated → Unassigned Gap — cap at 12
        this.upcomingEvents.set([
          ...compEv,
          ...certEv,
          ...gapEv.filter(e => e.label === 'Escalated'),
          ...gapEv.filter(e => e.label === 'Skill Gap'),
        ].slice(0, 12));
      };

      // 1. Non-compliant employees from compliance summary records
      this.compliance.getComplianceSummary().subscribe({
        next: (summary) => {
          summary.records
            .filter(r => !r.status)
            .forEach(r => compEv.push({
              id:     `nc-${r.complianceId}`,
              date:   r.date ? new Date(r.date).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }) : '—',
              course: r.courseName,
              label:  'Non-Compliant',
              detail: r.employeeName,
              link:   '/compliance',
            }));
          cDone = true; mergeHrEvents();
        },
        error: () => { cDone = true; mergeHrEvents(); }
      });

      // 2. Certs expiring within 30 days
      this.certifications.getAll().subscribe({
        next: (data) => {
          const now  = new Date();
          const in30 = new Date(now.getTime() + 30 * 86_400_000);
          data
            .filter(c => c.expiryDate && new Date(c.expiryDate) > now && new Date(c.expiryDate) <= in30)
            .sort((a, b) => new Date(a.expiryDate).getTime() - new Date(b.expiryDate).getTime())
            .forEach(c => {
              const daysLeft = Math.ceil((new Date(c.expiryDate).getTime() - now.getTime()) / 86_400_000);
              certEv.push({
                id:     `ec-${c.certificationId}`,
                date:   new Date(c.expiryDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
                course: c.courseName,
                label:  'Expiring Cert',
                detail: `${c.employeeName} · expires in ${daysLeft}d`,
                link:   '/compliance',
              });
            });
          certsDone2 = true; mergeHrEvents();
        },
        error: () => { certsDone2 = true; mergeHrEvents(); }
      });

      // 3. Escalated gaps first, then open gaps with no training assigned
      this.skillGapSvc.getAll({ status: 'Open' }).subscribe({
        next: (data) => {
          data.forEach(g => gapEv.push({
            id:     `sg-${g.skillGapID}`,
            date:   g.dateIdentified ? new Date(g.dateIdentified).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }) : '—',
            course: g.competencyName,
            label:  g.isEscalated ? 'Escalated' : 'Skill Gap',
            detail: `${g.employeeName}${g.trainingCourseName ? ' · ' + g.trainingCourseName : ' · No training assigned'}`,
            link:   '/skill-gaps',
          }));
          gDone = true; mergeHrEvents();
        },
        error: () => { gDone = true; mergeHrEvents(); }
      });

    } else {
      // Admin: pending profile requests first, then recent enrollments
      type AdminEv = { id: string; date: string; course: string; label: 'Pending Review' | 'Enrolled'; detail: string; link: string };
      let profileEvDone = false, enrollEvDone = false;
      let profileEvs: AdminEv[] = [];
      let enrollEvs: AdminEv[] = [];

      const mergeAdminEvents = () => {
        if (!profileEvDone || !enrollEvDone) return;
        this.upcomingEvents.set([...profileEvs, ...enrollEvs].slice(0, 12));
      };

      this.profileRequestSvc.getPending().subscribe({
        next: data => {
          profileEvs = data.map(r => ({
            id:     `pr-${r.requestID}`,
            date:   new Date(r.requestedAt).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
            course: [r.requestedName, r.requestedPhone ? '· ' + r.requestedPhone : ''].filter(Boolean).join(' ') || 'Profile Update',
            label:  'Pending Review' as const,
            detail: `${r.userName} (${r.userRole})`,
            link:   '/iam',
          }));
          profileEvDone = true; mergeAdminEvents();
        },
        error: () => { profileEvDone = true; mergeAdminEvents(); }
      });

      this.enrollmentSvc.getAll().subscribe({
        next: data => {
          enrollEvs = data.slice(0, 8).map(e => ({
            id:     `e-${e.enrollmentId}`,
            date:   new Date(e.enrollmentDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
            course: e.courseName,
            label:  'Enrolled' as const,
            detail: e.employeeName,
            link:   '/enrollment',
          }));
          enrollEvDone = true; mergeAdminEvents();
        },
        error: () => { enrollEvDone = true; mergeAdminEvents(); }
      });
    }

    // Reload dashboard stats when another user's action creates a notification.
    this.signalRSub = this.signalR.notificationReceived$.subscribe(() => {
      const r = this.role();
      if (r === 'Trainer') {
        this.assessmentSvc.getPendingResults().subscribe({
          next: data => this.pendingReviews.set(data.length),
          error: () => {}
        });
        this.refreshTrainerEvents();
      }
      if (r === 'Employee') {
        this.enrollmentSvc.getAll().subscribe({
          next: data => this.myEnrolled.set(data.filter(e => e.status === 'Enrolled').length),
          error: () => {}
        });
      }
    });
  }

  ngOnDestroy() {
    this.signalRSub?.unsubscribe();
  }

  get isEmployee() { return this.role() === 'Employee'; }
  get isTrainer()  { return this.role() === 'Trainer'; }
  get isManager()  { return this.role() === 'Manager'; }
  get isHR()       { return this.role() === 'HR'; }
  get isAdmin()    { return this.role() === 'Admin'; }

  private refreshTrainerEvents(finalizeLoading = false) {
    type TrainerEvent = {
      id: string; date: string; course: string;
      label: 'Assessment' | 'Start Module' | 'Course Completion' | 'Enrolled' | 'Attendance Request' | 'Enrollment Approval' | 'Pending Review' | 'Overdue' | 'Non-Compliant' | 'Expiring Cert' | 'Skill Gap' | 'Escalated';
      detail: string; link: string;
    };
    const events: TrainerEvent[] = [];
    let aDone = false, eDone = false, pDone = false;

    const done = () => {
      if (!aDone || !eDone || !pDone) return;
      this.upcomingEvents.set([...events].sort((a, b) => a.date.localeCompare(b.date)));
      if (finalizeLoading) this.loading.set(false);
    };

    this.enrollmentSvc.getAllPendingAttendanceRequests().subscribe({
      next: (data) => {
        data.forEach(r => events.push({
          id: `ar-${r.requestID}`,
          date: new Date(r.requestDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
          course: r.courseName,
          label: 'Attendance Request',
          detail: r.employeeName,
          link: '/enrollment',
        }));
        aDone = true; done();
      },
      error: () => { aDone = true; done(); }
    });

    this.enrollmentSvc.getAll().subscribe({
      next: (data) => {
        data.filter(e => e.status === 'Waitlist').forEach(e => events.push({
          id: `wa-${e.enrollmentId}`,
          date: new Date(e.enrollmentDate).toLocaleDateString('en-US', { month: 'short', day: '2-digit' }),
          course: e.courseName,
          label: 'Enrollment Approval',
          detail: e.employeeName,
          link: '/enrollment',
        }));
        eDone = true; done();
      },
      error: () => { eDone = true; done(); }
    });

    this.assessmentSvc.getPendingResults().subscribe({
      next: (data) => {
        data.forEach(r => events.push({
          id: `pr-${r.assessmentId}-${r.employeeId}`,
          date: '—',
          course: r.courseName,
          label: 'Pending Review',
          detail: `${r.employeeName} · ${r.score}/${r.maxScore}`,
          link: '/assessments',
        }));
        pDone = true; done();
      },
      error: () => { pDone = true; done(); }
    });
  }
}
