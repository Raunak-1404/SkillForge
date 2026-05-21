import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { TeamService } from '../../core/services/team.service';
import { CourseService } from '../../core/services/course.service';
import { UserService } from '../../core/services/user.service';
import { EnrollmentService } from '../../core/services/enrollment.service';
import { SharedModule } from '../../shared/shared.module';
import { Team, Course, User, EnrollmentResponse, AssignedCourse, TeamMemberAttendance } from '../../core/models';

@Component({
  selector: 'app-teams',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './teams.html',
})
export class TeamsComponent implements OnInit {
  private teamSvc       = inject(TeamService);
  private courseSvc     = inject(CourseService);
  private userSvc       = inject(UserService);
  private enrollmentSvc = inject(EnrollmentService);

  // view: 'list' | 'create' | 'edit' | 'assign' | 'assign-member'
  view          = signal<'list' | 'create' | 'edit' | 'assign' | 'assign-member'>('list');

  // Member course-progress panel (key = `${teamId}-${employeeId}`)
  memberProgressKey = signal<string | null>(null);

  toggleMemberProgress(teamId: number, employeeId: number) {
    const key = `${teamId}-${employeeId}`;
    this.memberProgressKey.set(this.memberProgressKey() === key ? null : key);
  }
  isMemberProgressOpen(teamId: number, employeeId: number): boolean {
    return this.memberProgressKey() === `${teamId}-${employeeId}`;
  }

  // Attendance panel
  attendanceData    = signal<TeamMemberAttendance[]>([]);
  attendanceTeamId  = signal<number | null>(null);
  attendanceLoading = signal(false);

  // Deadline editing (inline on the detail panel)
  editDeadlineKey   = signal<string | null>(null);  // `${teamId}-${courseId}`
  editDeadlineValue = signal('');

  // Deadline field in the assign-course form
  assignDeadline    = signal('');

  teams         = signal<Team[]>([]);
  enrollments   = signal<EnrollmentResponse[]>([]);
  loading       = signal(true);
  error         = signal<string | null>(null);

  expandedTeamId = signal<number | null>(null);

  selectedTeam  = signal<Team | null>(null);

  // Form fields
  formName      = signal('');
  formDesc      = signal('');
  submitting    = signal(false);

  // Member selection
  allEmployees  = signal<User[]>([]);
  memberIds     = signal<Set<number>>(new Set());

  // Course assignment (team)
  courses          = signal<Course[]>([]);
  assignCourseId   = signal<number | null>(null);
  assigning        = signal(false);

  // Individual member course assignment
  selectedMemberId       = signal<number | null>(null);
  selectedMemberName     = signal('');
  assignMemberCourseId   = signal<number | null>(null);
  assigningMember        = signal(false);

  // Toast
  toast     = signal('');
  toastType = signal<'success' | 'error'>('success');

  // ── Computed detail for expanded team ────────────────────────────────────
  readonly teamDetailData = computed(() => {
    const teamId = this.expandedTeamId();
    if (!teamId) return null;
    const team = this.teams().find(t => t.teamId === teamId);
    if (!team) return null;

    const memberIds = new Set(team.members.map(m => m.employeeId));
    const assignedCourseIds = new Set(team.assignedCourses.map(ac => ac.courseId));
    const teamEnrollments = this.enrollments().filter(
      e => memberIds.has(e.employeeId) && assignedCourseIds.has(e.courseId)
    );

    const courseMap = new Map<number, { courseId: number; courseName: string; deadline?: string | null; inProgress: number; completed: number; waitlist: number }>();
    // Seed courseMap from assignedCourses so even courses with 0 enrollments appear
    for (const ac of team.assignedCourses) {
      courseMap.set(ac.courseId, { courseId: ac.courseId, courseName: ac.courseName, deadline: ac.deadline, inProgress: 0, completed: 0, waitlist: 0 });
    }
    for (const e of teamEnrollments) {
      const g = courseMap.get(e.courseId)!;
      if (e.status === 'Completed')     g.completed++;
      else if (e.status === 'Enrolled') g.inProgress++;
      else                              g.waitlist++;
    }

    const completedCount = teamEnrollments.filter(e => e.status === 'Completed').length;
    const presentCount   = teamEnrollments.filter(e => e.lastAttendance === 'Present').length;
    const absentCount    = teamEnrollments.filter(e => e.lastAttendance === 'Absent').length;

    const members = team.members.map(m => {
      const mEnrolls = this.enrollments().filter(
        e => e.employeeId === m.employeeId && assignedCourseIds.has(e.courseId)
      );
      // Per-course breakdown for this member across all assigned courses
      const courseProgress = team.assignedCourses.map(ac => {
        const enrol = mEnrolls.find(e => e.courseId === ac.courseId);
        return {
          courseId:   ac.courseId,
          courseName: ac.courseName,
          deadline:   ac.deadline,
          status:     enrol ? enrol.status : 'Not Enrolled',
          enrollmentDate: enrol?.enrollmentDate ?? null,
        };
      });
      return {
        ...m,
        enrollments:    mEnrolls,
        completed:      mEnrolls.filter(e => e.status === 'Completed').length,
        inProgress:     mEnrolls.filter(e => e.status === 'Enrolled').length,
        courseProgress,
      };
    });

    return {
      team,
      totalEnrollments: teamEnrollments.length,
      completedCount,
      completionRate: teamEnrollments.length > 0 ? Math.round(completedCount / teamEnrollments.length * 100) : 0,
      presentCount,
      absentCount,
      courses: Array.from(courseMap.values()),
      members,
    };
  });

  // Quick stats per team card
  teamQuickStats(team: Team) {
    const memberIds        = new Set(team.members.map(m => m.employeeId));
    const assignedCourseIds = new Set(team.assignedCourses.map(ac => ac.courseId));
    const enrols = this.enrollments().filter(
      e => memberIds.has(e.employeeId) && assignedCourseIds.has(e.courseId)
    );
    const completed = enrols.filter(e => e.status === 'Completed').length;
    return {
      totalEnrollments: enrols.length,
      completionRate:   enrols.length > 0 ? Math.round(completed / enrols.length * 100) : 0,
      presentCount:     enrols.filter(e => e.lastAttendance === 'Present').length,
    };
  }

  toggleTeamDetail(teamId: number) {
    this.expandedTeamId.set(this.expandedTeamId() === teamId ? null : teamId);
  }

  ngOnInit() {
    this.loadTeams();
    this.enrollmentSvc.getAll().subscribe({
      next: data => this.enrollments.set(data),
      error: () => {}
    });
    this.userSvc.getAll().subscribe({
      next: users => this.allEmployees.set(users.filter(u => u.roleName === 'Employee' && u.status)),
      error: () => {}
    });
    this.courseSvc.getAll().subscribe({
      next: data => this.courses.set(data.filter(c => c.status)),
      error: () => {}
    });
  }

  loadTeams() {
    this.loading.set(true);
    this.teamSvc.getMyTeams().subscribe({
      next: data => { this.teams.set(data); this.loading.set(false); },
      error: err => { this.error.set(err?.error?.message ?? 'Failed to load teams.'); this.loading.set(false); }
    });
  }

  // ── Create ────────────────────────────────────────────────────────────────
  startCreate() {
    this.formName.set('');
    this.formDesc.set('');
    this.view.set('create');
  }

  submitCreate() {
    const name = this.formName().trim();
    if (!name) return;
    this.submitting.set(true);
    this.teamSvc.createTeam({ name, description: this.formDesc().trim() || undefined }).subscribe({
      next: team => {
        this.teams.update(list => [...list, team]);
        this.submitting.set(false);
        this.showToast('Team created!', 'success');
        this.view.set('list');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to create team.', 'error');
        this.submitting.set(false);
      }
    });
  }

  // ── Edit ──────────────────────────────────────────────────────────────────
  startEdit(team: Team) {
    this.selectedTeam.set(team);
    this.formName.set(team.name);
    this.formDesc.set(team.description ?? '');
    this.memberIds.set(new Set(team.members.map(m => m.employeeId)));
    this.view.set('edit');
  }

  toggleMember(id: number) {
    this.memberIds.update(set => {
      const next = new Set(set);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  isMember(id: number): boolean {
    return this.memberIds().has(id);
  }

  submitEdit() {
    const team = this.selectedTeam();
    const name = this.formName().trim();
    if (!team || !name) return;
    this.submitting.set(true);
    this.teamSvc.updateTeam(team.teamId, {
      name,
      description: this.formDesc().trim() || undefined,
      employeeIds: [...this.memberIds()]
    }).subscribe({
      next: updated => {
        this.teams.update(list => list.map(t => t.teamId === updated.teamId ? updated : t));
        if (this.expandedTeamId() === updated.teamId) this.expandedTeamId.set(updated.teamId);
        this.submitting.set(false);
        this.showToast('Team updated!', 'success');
        this.view.set('list');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to update team.', 'error');
        this.submitting.set(false);
      }
    });
  }

  // ── Delete ────────────────────────────────────────────────────────────────
  deleteTeam(team: Team) {
    if (!confirm(`Delete team "${team.name}"?`)) return;
    this.teamSvc.deleteTeam(team.teamId).subscribe({
      next: () => {
        this.teams.update(list => list.filter(t => t.teamId !== team.teamId));
        if (this.expandedTeamId() === team.teamId) this.expandedTeamId.set(null);
        this.showToast('Team deleted.', 'success');
      },
      error: err => this.showToast(err?.error?.message ?? 'Failed to delete team.', 'error')
    });
  }

  // ── Assign Course ─────────────────────────────────────────────────────────
  startAssign(team: Team) {
    this.selectedTeam.set(team);
    this.assignCourseId.set(null);
    this.assignDeadline.set('');
    this.view.set('assign');
  }

  submitAssign() {
    const team = this.selectedTeam();
    const courseId = this.assignCourseId();
    if (!team || !courseId) return;
    this.assigning.set(true);
    const deadline = this.assignDeadline() || null;
    this.teamSvc.assignCourse(team.teamId, courseId, deadline).subscribe({
      next: () => {
        this.assigning.set(false);
        this.showToast('Course assigned to team!', 'success');
        this.enrollmentSvc.getAll().subscribe({ next: d => this.enrollments.set(d), error: () => {} });
        this.loadTeams();
        this.view.set('list');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to assign course.', 'error');
        this.assigning.set(false);
      }
    });
  }

  // ── Remove Course from Team ───────────────────────────────────────────────
  removeCourseFromTeam(teamId: number, courseId: number, courseName: string) {
    if (!confirm(`Remove "${courseName}" from this team? This will not unenroll members.`)) return;
    this.teamSvc.removeCourse(teamId, courseId).subscribe({
      next: () => {
        this.showToast('Course removed from team.', 'success');
        this.loadTeams();
        this.enrollmentSvc.getAll().subscribe({ next: d => this.enrollments.set(d), error: () => {} });
      },
      error: err => this.showToast(err?.error?.message ?? 'Failed to remove course.', 'error')
    });
  }

  // ── Attendance Panel ──────────────────────────────────────────────────────
  viewAttendance(teamId: number) {
    if (this.attendanceTeamId() === teamId) {
      this.attendanceTeamId.set(null);
      return;
    }
    this.attendanceTeamId.set(teamId);
    this.attendanceLoading.set(true);
    this.teamSvc.getTeamAttendance(teamId).subscribe({
      next: data => { this.attendanceData.set(data); this.attendanceLoading.set(false); },
      error: () => { this.attendanceLoading.set(false); }
    });
  }

  attendanceForTeam() {
    return this.attendanceData().filter(a => {
      const team = this.teams().find(t => t.teamId === this.attendanceTeamId());
      return team?.members.some(m => m.employeeId === a.employeeId) ?? false;
    });
  }

  // ── Withdraw / Complete Member ────────────────────────────────────────────
  withdrawMemberFromCourse(teamId: number, employeeId: number, courseId: number, employeeName: string, courseName: string) {
    if (!confirm(`Withdraw ${employeeName} from "${courseName}"? Their progress will be preserved but they will be marked inactive.`)) return;
    this.teamSvc.withdrawMember(teamId, employeeId, courseId).subscribe({
      next: () => {
        this.showToast(`${employeeName} withdrawn from "${courseName}".`, 'success');
        this.enrollmentSvc.getAll().subscribe({ next: d => this.enrollments.set(d), error: () => {} });
      },
      error: err => this.showToast(err?.error?.message ?? 'Failed to withdraw.', 'error')
    });
  }

  completeMemberCourse(teamId: number, employeeId: number, courseId: number, employeeName: string, courseName: string) {
    if (!confirm(`Mark ${employeeName}'s enrollment in "${courseName}" as complete?`)) return;
    this.teamSvc.completeMember(teamId, employeeId, courseId).subscribe({
      next: () => {
        this.showToast(`${employeeName} marked as complete for "${courseName}".`, 'success');
        this.enrollmentSvc.getAll().subscribe({ next: d => this.enrollments.set(d), error: () => {} });
      },
      error: err => this.showToast(err?.error?.message ?? 'Failed to mark complete.', 'error')
    });
  }

  // ── Deadline Editing ──────────────────────────────────────────────────────
  startEditDeadline(teamId: number, courseId: number, currentDeadline?: string | null) {
    this.editDeadlineKey.set(`${teamId}-${courseId}`);
    this.editDeadlineValue.set(currentDeadline ? currentDeadline.substring(0, 10) : '');
  }

  cancelEditDeadline() {
    this.editDeadlineKey.set(null);
    this.editDeadlineValue.set('');
  }

  submitDeadline(teamId: number, courseId: number) {
    const val = this.editDeadlineValue() || null;
    this.teamSvc.setDeadline(teamId, courseId, val).subscribe({
      next: () => {
        this.showToast('Deadline updated.', 'success');
        this.cancelEditDeadline();
        this.loadTeams();
      },
      error: err => this.showToast(err?.error?.message ?? 'Failed to update deadline.', 'error')
    });
  }

  isEditingDeadline(teamId: number, courseId: number): boolean {
    return this.editDeadlineKey() === `${teamId}-${courseId}`;
  }

  // ── Assign Course to Individual Member ───────────────────────────────────
  startAssignMember(team: Team, memberId: number, memberName: string) {
    this.selectedTeam.set(team);
    this.selectedMemberId.set(memberId);
    this.selectedMemberName.set(memberName);
    this.assignMemberCourseId.set(null);
    this.view.set('assign-member');
  }

  submitAssignMember() {
    const team     = this.selectedTeam();
    const memberId = this.selectedMemberId();
    const courseId = this.assignMemberCourseId();
    if (!team || !memberId || !courseId) return;
    this.assigningMember.set(true);
    this.teamSvc.assignCourseToMember(team.teamId, memberId, courseId).subscribe({
      next: res => {
        this.assigningMember.set(false);
        this.enrollmentSvc.getAll().subscribe({ next: d => this.enrollments.set(d), error: () => {} });
        this.loadTeams();
        if (res.alreadyEnrolled) {
          this.showToast(
            `${this.selectedMemberName()} is already enrolled in this course. It has been added to the team's tracking.`,
            'success'
          );
          // Stay on the form so the manager is aware — they can pick a different course or go back
        } else {
          this.showToast('Course assigned to member!', 'success');
          this.view.set('list');
        }
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to assign course.', 'error');
        this.assigningMember.set(false);
      }
    });
  }

  // ── Helpers ───────────────────────────────────────────────────────────────
  showToast(msg: string, type: 'success' | 'error') {
    this.toast.set(msg);
    this.toastType.set(type);
    setTimeout(() => this.toast.set(''), 3500);
  }
}
