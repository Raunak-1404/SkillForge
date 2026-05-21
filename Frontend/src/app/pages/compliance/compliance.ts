import { Component, inject, OnInit, OnDestroy, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { SharedModule } from '../../shared/shared.module';
import { ComplianceService } from '../../core/services/compliance.service';
import { AuthService } from '../../core/services/auth.service';
import { SignalRService } from '../../core/services/signalr.service';
import { UserService } from '../../core/services/user.service';
import { CertificationService } from '../../core/services/certification.service';
import { ComplianceSummary, AuditLogItem, ComplianceItem, User, CertificationResponse } from '../../core/models';

@Component({
  selector: 'app-compliance',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './compliance.html',
})
export class ComplianceComponent implements OnInit, OnDestroy {
  private svc     = inject(ComplianceService);
  readonly auth   = inject(AuthService);
  private signalR = inject(SignalRService);
  private userSvc = inject(UserService);
  private certSvc = inject(CertificationService);
  private subs: Subscription[] = [];

  summary   = signal<ComplianceSummary | null>(null);
  auditLogs = signal<AuditLogItem[]>([]);

  complianceLoading = signal(false);
  auditLoading      = signal(false);
  refreshLoading    = signal(false);

  toast     = signal('');
  toastType = signal<'success' | 'error'>('success');

  // ── Compliance filters ────────────────────────────────────────────────────
  employeeSearch  = signal('');
  statusFilter    = signal<'All' | 'Compliant' | 'Non-Compliant'>('All');

  // ── Audit log filters ─────────────────────────────────────────────────────
  auditSearch     = signal('');          // free-text across action + resource
  auditAction     = signal('All');       // distinct action values
  auditDateFrom   = signal('');          // ISO date string YYYY-MM-DD
  auditDateTo     = signal('');

  // ── Audit category buckets ────────────────────────────────────────────────
  // Maps a display label to the action substrings it covers.
  readonly auditCategories: { label: string; match: string[] }[] = [
    { label: 'All',          match: [] },
    { label: 'Login',        match: ['Login SuccessFul', 'Login Failed'] },
    { label: 'User',         match: ['UserRegistered', 'UserUpdated', 'UserActivated', 'UserDeactivated', 'UserDeleted'] },
    { label: 'Enrollment',   match: ['Enrolled', 'Waitlisted', 'EnrollmentStatus'] },
    { label: 'Course',       match: ['CourseCreated', 'CourseAccessed', 'Module Created', 'Module Creation'] },
    { label: 'Team',         match: ['TeamCreated', 'TeamUpdated', 'TeamDeleted', 'TeamCourseAssigned', 'TeamCourseRemoved', 'MemberWithdrawn', 'MemberCompleted', 'MemberCourseAssigned', 'DeadlineSet'] },
    { label: 'Assessment',   match: ['AssessmentCreated', 'Submit Assessment', 'EvaluateResult'] },
    { label: 'Attendance',   match: ['AttendanceMarked'] },
    { label: 'Certification',match: ['CertificationIssued'] },
    { label: 'Compliance',   match: ['ComplianceRecordCreated', 'ComplianceRefreshed'] },
    { label: 'Report',       match: ['ReportGenerated'] },
    { label: 'Exception',    match: ['Exception'] },
  ];

  get filteredAuditLogs(): AuditLogItem[] {
    const search   = this.auditSearch().toLowerCase().trim();
    const category = this.auditAction();
    const from     = this.auditDateFrom() ? new Date(this.auditDateFrom()).setHours(0, 0, 0, 0) : null;
    const to       = this.auditDateTo()   ? new Date(this.auditDateTo()).setHours(23, 59, 59, 999) : null;

    const bucket = this.auditCategories.find(c => c.label === category);

    return this.auditLogs().filter(l => {
      const matchSearch = !search
        || l.action.toLowerCase().includes(search)
        || l.resource.toLowerCase().includes(search);
      const matchCategory = !bucket || bucket.label === 'All'
        || bucket.match.some(m => l.action.toLowerCase().includes(m.toLowerCase()));
      const ts = new Date(l.timestamp).getTime();
      const matchFrom = !from || ts >= from;
      const matchTo   = !to   || ts <= to;
      return matchSearch && matchCategory && matchFrom && matchTo;
    });
  }

  resetAuditFilters() {
    this.auditSearch.set('');
    this.auditAction.set('All');
    this.auditDateFrom.set('');
    this.auditDateTo.set('');
  }

  // ── Create compliance record form ─────────────────────────────────────────
  showCreateForm    = signal(false);
  createLoading     = signal(false);
  allEmployees      = signal<User[]>([]);
  allCertifications = signal<CertificationResponse[]>([]);
  createEmployeeId  = signal<number | null>(null);
  createCertId      = signal<number | null>(null);
  createStatus      = signal<boolean>(true);
  createDate        = signal('');

  get employeeOptions(): User[] {
    return this.allEmployees().filter(u => u.roleName === 'Employee');
  }

  get certOptionsForEmployee(): CertificationResponse[] {
    const empId = this.createEmployeeId();
    if (!empId) return [];
    return this.allCertifications().filter(c => c.employeeId === empId);
  }

  openCreateForm() {
    this.showCreateForm.set(true);
    if (this.allEmployees().length === 0) {
      this.userSvc.getAll().subscribe({ next: users => this.allEmployees.set(users) });
    }
    if (this.allCertifications().length === 0) {
      this.certSvc.getAll().subscribe({ next: certs => this.allCertifications.set(certs) });
    }
  }

  cancelCreateForm() {
    this.showCreateForm.set(false);
    this.createEmployeeId.set(null);
    this.createCertId.set(null);
    this.createStatus.set(true);
    this.createDate.set('');
  }

  onCreateEmployeeChange(id: string) {
    this.createEmployeeId.set(+id || null);
    this.createCertId.set(null);
  }

  submitCreateRecord() {
    const empId  = this.createEmployeeId();
    const certId = this.createCertId();
    if (!empId || !certId) return;
    this.createLoading.set(true);
    this.svc.createRecord({
      employeeId: empId,
      certificationId: certId,
      status: this.createStatus(),
      date: this.createDate() || undefined,
    }).subscribe({
      next: () => {
        this.showToast('Compliance record created.', 'success');
        this.createLoading.set(false);
        this.cancelCreateForm();
        this.loadSummary();
      },
      error: err => {
        this.showToast(err?.error ?? 'Failed to create record.', 'error');
        this.createLoading.set(false);
      }
    });
  }

  // ── Toggle compliance status ──────────────────────────────────────────────
  toggleLoading = signal<number | null>(null);

  toggleStatus(record: ComplianceItem) {
    this.toggleLoading.set(record.complianceId);
    this.svc.toggleStatus(record.complianceId).subscribe({
      next: () => {
        this.toggleLoading.set(null);
        this.loadSummary();
      },
      error: err => {
        this.showToast(err?.error ?? 'Failed to toggle status.', 'error');
        this.toggleLoading.set(null);
      }
    });
  }

  // ── Drill-down (expand per employee) ─────────────────────────────────────
  expandedEmployee = signal<number | null>(null);

  get isHR()       { return this.auth.hasRole('HR'); }
  get isAdminOrHR() { return this.auth.hasRole('Admin', 'HR'); }

  // ── Filtered compliance records ───────────────────────────────────────────
  get filteredRecords(): ComplianceItem[] {
    const records = this.summary()?.records ?? [];
    const search  = this.employeeSearch().toLowerCase().trim();
    const status  = this.statusFilter();
    return records.filter(r => {
      const nameMatch   = !search || r.employeeName.toLowerCase().includes(search);
      const statusMatch = status === 'All'
        || (status === 'Compliant'     &&  r.status)
        || (status === 'Non-Compliant' && !r.status);
      return nameMatch && statusMatch;
    });
  }

  // ── Employee groups for drill-down ────────────────────────────────────────
  get employeeGroups(): { employeeId: number; employeeName: string; records: ComplianceItem[]; compliantCount: number }[] {
    const map = new Map<number, { employeeId: number; employeeName: string; records: ComplianceItem[] }>();
    for (const r of this.filteredRecords) {
      if (!map.has(r.employeeId)) {
        map.set(r.employeeId, { employeeId: r.employeeId, employeeName: r.employeeName, records: [] });
      }
      map.get(r.employeeId)!.records.push(r);
    }
    return Array.from(map.values()).map(g => ({
      ...g,
      compliantCount: g.records.filter(r => r.status).length,
    }));
  }

  toggleEmployee(id: number) {
    this.expandedEmployee.set(this.expandedEmployee() === id ? null : id);
  }

  resetFilters() {
    this.employeeSearch.set('');
    this.statusFilter.set('All');
    this.expandedEmployee.set(null);
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit() {
    if (this.isHR)        this.loadSummary();
    if (this.isAdminOrHR) this.loadAuditLogs();

    // Reload when certifications change (e.g. revoked/expired → compliance status changes)
    this.subs.push(
      this.signalR.notificationReceived$.subscribe(ev => {
        if (ev.category === 'Certification' || ev.category === 'Compliance') {
          if (this.isHR)        this.loadSummary();
          if (this.isAdminOrHR) this.loadAuditLogs();
        }
      })
    );
  }

  ngOnDestroy() {
    this.subs.forEach(s => s.unsubscribe());
  }

  loadSummary() {
    this.complianceLoading.set(true);
    this.svc.getComplianceSummary().subscribe({
      next:  data => { this.summary.set(data); this.complianceLoading.set(false); },
      error: ()   => { this.complianceLoading.set(false); }
    });
  }

  loadAuditLogs() {
    this.auditLoading.set(true);
    this.svc.getAuditLogs().subscribe({
      next:  logs => { this.auditLogs.set(logs); this.auditLoading.set(false); },
      error: ()   => { this.auditLoading.set(false); }
    });
  }

  runComplianceCheck() {
    this.refreshLoading.set(true);
    this.svc.runComplianceCheck().subscribe({
      next: msg => {
        this.showToast(msg || 'Compliance records refreshed.', 'success');
        this.refreshLoading.set(false);
        this.loadSummary();
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Compliance check failed.', 'error');
        this.refreshLoading.set(false);
      }
    });
  }

  complianceStatus(status: boolean) { return status ? 'Compliant' : 'Non-Compliant'; }

  showToast(msg: string, type: 'success' | 'error') {
    this.toast.set(msg);
    this.toastType.set(type);
    setTimeout(() => this.toast.set(''), 4000);
  }
}
