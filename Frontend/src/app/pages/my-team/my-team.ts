import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { TeamService } from '../../core/services/team.service';
import { EnrollmentService } from '../../core/services/enrollment.service';
import { SharedModule } from '../../shared/shared.module';
import { Team, EnrollmentResponse } from '../../core/models';

@Component({
  selector: 'app-my-team',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './my-team.html',
})
export class MyTeamComponent implements OnInit {
  private teamSvc       = inject(TeamService);
  private enrollmentSvc = inject(EnrollmentService);

  teams       = signal<Team[]>([]);
  enrollments = signal<EnrollmentResponse[]>([]);
  loading     = signal(true);
  error       = signal<string | null>(null);

  expandedTeamId = signal<number | null>(null);

  ngOnInit() {
    this.teamSvc.getMyMemberships().subscribe({
      next: data => { this.teams.set(data); this.loading.set(false); },
      error: err  => { this.error.set(err?.error?.message ?? 'Failed to load teams.'); this.loading.set(false); }
    });
    this.enrollmentSvc.getAll().subscribe({
      next: data => this.enrollments.set(data),
      error: () => {}
    });
  }

  toggleTeamDetail(teamId: number) {
    this.expandedTeamId.set(this.expandedTeamId() === teamId ? null : teamId);
  }

  // Quick stats for team card — based on employee's own enrollments in team's assigned courses
  teamQuickStats(team: Team) {
    const assignedIds = new Set(team.assignedCourses.map(ac => ac.courseId));
    const myEnrolls   = this.enrollments().filter(e => assignedIds.has(e.courseId));
    const completed   = myEnrolls.filter(e => e.status === 'Completed').length;
    return {
      assignedCount:  team.assignedCourses.length,
      myEnrolled:     myEnrolls.length,
      completed,
      completionRate: myEnrolls.length > 0 ? Math.round(completed / myEnrolls.length * 100) : 0,
    };
  }

  // Expanded detail — personal progress per assigned course + member list
  readonly teamDetailData = computed(() => {
    const teamId = this.expandedTeamId();
    if (!teamId) return null;
    const team = this.teams().find(t => t.teamId === teamId);
    if (!team) return null;

    const assignedIds = new Set(team.assignedCourses.map(ac => ac.courseId));
    const myEnrolls   = this.enrollments().filter(e => assignedIds.has(e.courseId));
    const completed   = myEnrolls.filter(e => e.status === 'Completed').length;

    const courses = team.assignedCourses.map(ac => {
      const enroll = myEnrolls.find(e => e.courseId === ac.courseId);
      return {
        courseId:       ac.courseId,
        courseName:     ac.courseName,
        status:         enroll?.status ?? 'Not Enrolled',
        lastAttendance: enroll?.lastAttendance ?? '—',
        enrollmentDate: enroll?.enrollmentDate ?? null,
      };
    });

    return {
      team,
      courses,
      myEnrolled:     myEnrolls.length,
      completed,
      completionRate: myEnrolls.length > 0 ? Math.round(completed / myEnrolls.length * 100) : 0,
      presentCount:   myEnrolls.filter(e => e.lastAttendance === 'Present').length,
      absentCount:    myEnrolls.filter(e => e.lastAttendance === 'Absent').length,
    };
  });
}
