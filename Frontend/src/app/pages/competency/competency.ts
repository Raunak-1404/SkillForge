import { Component, inject, signal, OnInit, OnDestroy } from '@angular/core';
import { Subscription } from 'rxjs';
import { FormBuilder, Validators } from '@angular/forms';
import { AuthService } from '../../core/services/auth.service';
import { CompetencyService } from '../../core/services/competency.service';
import { SkillGapService } from '../../core/services/skill-gap.service';
import { SelfAssessmentService } from '../../core/services/self-assessment.service';
import { CourseService } from '../../core/services/course.service';
import { EnrollmentService } from '../../core/services/enrollment.service';
import { UserService } from '../../core/services/user.service';
import { SignalRService } from '../../core/services/signalr.service';
import { SharedModule } from '../../shared/shared.module';
import {
  CompetencyMatrixEntry, SkillGapItem, Course, BulkEnrollResult,
  CompetencyItem, User, SelfAssessmentItem, CreateSelfAssessmentRequest
} from '../../core/models';

@Component({
  selector: 'app-competency',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './competency.html',
})
export class CompetencyComponent implements OnInit, OnDestroy {
  private auth                  = inject(AuthService);
  private competencyService     = inject(CompetencyService);
  private skillGapService       = inject(SkillGapService);
  private selfAssessmentService = inject(SelfAssessmentService);
  private courseService         = inject(CourseService);
  private enrollmentService     = inject(EnrollmentService);
  private userService           = inject(UserService);
  private signalR               = inject(SignalRService);
  private fb                    = inject(FormBuilder);
  private subs: Subscription[]  = [];

  // ── Role ──────────────────────────────────────────────────────────────────
  get isEmployee() { return this.auth.hasRole('Employee'); }
  get isManager()  { return this.auth.hasRole('Manager', 'Admin', 'HR'); }
  get isHR()       { return this.auth.hasRole('HR', 'Admin'); }
  get myUserId()   { return this.auth.userId() ?? 0; }

  // ── Raw data ──────────────────────────────────────────────────────────────
  matrix: CompetencyMatrixEntry[] = [];
  skillGaps: SkillGapItem[]       = [];
  myGaps: SkillGapItem[]          = [];

  loadingMatrix = signal(true);
  loadingGaps   = signal(true);
  matrixError   = signal<string | null>(null);
  gapsError     = signal<string | null>(null);

  // ── Filters ───────────────────────────────────────────────────────────────
  employeeSearch = signal('');
  gapLevelFilter = signal('All');
  statusFilter   = signal('All');

  get filteredMatrix(): CompetencyMatrixEntry[] {
    const s = this.employeeSearch().toLowerCase().trim();
    if (!s) return this.matrix;
    return this.matrix.filter(e => e.employeeName.toLowerCase().includes(s));
  }

  get filteredGaps(): SkillGapItem[] {
    let list = this.skillGaps;
    const lvl = this.gapLevelFilter();
    if (lvl !== 'All') list = list.filter(g => g.gapLevel === lvl);
    const st = this.statusFilter();
    if (st !== 'All') list = list.filter(g => g.status === st);
    const s = this.employeeSearch().toLowerCase().trim();
    if (s) list = list.filter(g => g.employeeName.toLowerCase().includes(s));
    return list;
  }

  get openCount()       { return this.filteredGaps.filter(g => g.status === 'Open').length; }
  get inProgressCount() { return this.filteredGaps.filter(g => g.status === 'InProgress').length; }
  get closedCount()     { return this.filteredGaps.filter(g => g.status === 'Closed').length; }
  get escalatedCount()  { return this.filteredGaps.filter(g => g.isEscalated).length; }
  get highGapCount()    { return this.filteredGaps.filter(g => g.gapLevel === 'High').length; }
  get mediumGapCount()  { return this.filteredGaps.filter(g => g.gapLevel === 'Medium').length; }
  get lowGapCount()     { return this.filteredGaps.filter(g => g.gapLevel === 'Low').length; }

  // ── Toast ─────────────────────────────────────────────────────────────────
  toast     = signal('');
  toastType = signal<'success' | 'error'>('success');

  // ── Assign Training modal ─────────────────────────────────────────────────
  showAssignModal      = signal(false);
  assignTarget         = signal<{ gapId: number; employeeId: number; employeeName: string; competencyName: string; gapLevel: string } | null>(null);
  assignCourses        = signal<Course[]>([]);
  assignCoursesLoading = signal(false);
  assignCourseId       = signal<number | null>(null);
  assignSubmitting     = signal(false);
  assignResult         = signal<BulkEnrollResult | null>(null);

  // ── Close Gap modal ───────────────────────────────────────────────────────
  showCloseGapModal  = signal(false);
  gapToClose         = signal<SkillGapItem | null>(null);
  closeGapLoading    = signal(false);
  closeGapForm = this.fb.group({
    closureNote: ['']
  });

  // ── Competency CRUD ───────────────────────────────────────────────────────
  competencies        = signal<CompetencyItem[]>([]);
  competenciesLoading = signal(false);
  competencySearch    = signal('');

  get filteredCompetencies(): CompetencyItem[] {
    const s = this.competencySearch().toLowerCase().trim();
    if (!s) return this.competencies();
    return this.competencies().filter(c =>
      c.name.toLowerCase().includes(s) || c.description.toLowerCase().includes(s)
    );
  }

  showCreateCompetencyModal  = signal(false);
  createCompetencyLoading    = signal(false);
  createCompetencyForm = this.fb.group({
    name:        ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.maxLength(200)]],
    level:       ['Beginner', Validators.required],
  });

  editingCompetency     = signal<CompetencyItem | null>(null);
  editCompetencyLoading = signal(false);
  editCompetencyForm = this.fb.group({
    name:        ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.maxLength(200)]],
    level:       ['Beginner', Validators.required],
  });

  competencyToDelete        = signal<CompetencyItem | null>(null);
  showDeleteCompetencyModal = signal(false);
  deleteCompetencyLoading   = signal(false);

  // ── Skill Gap create/delete ───────────────────────────────────────────────
  showCreateGapModal = signal(false);
  createGapLoading   = signal(false);
  employees          = signal<User[]>([]);
  employeesLoading   = signal(false);
  createGapForm = this.fb.group({
    employeeId:     [null as number | null, Validators.required],
    competencyId:   [null as number | null, Validators.required],
    gapLevel:       ['Low', Validators.required],
    dateIdentified: ['', Validators.required],
  });

  gapToDelete       = signal<SkillGapItem | null>(null);
  showDeleteGapModal = signal(false);
  deleteGapLoading  = signal(false);

  // ── Self-assessment (employee) ────────────────────────────────────────────
  mySelfAssessments        = signal<SelfAssessmentItem[]>([]);
  selfAssessmentsLoading   = signal(false);
  showSelfAssessmentModal  = signal(false);
  selfAssessmentLoading    = signal(false);
  enrolledCompetencies     = signal<CompetencyItem[]>([]);
  enrolledCompLoading      = signal(false);
  selfAssessmentForm = this.fb.group({
    competencyId:  [null as number | null, Validators.required],
    selfRatedLevel: ['Beginner', Validators.required],
    notes:         ['', Validators.required],
    dateAssessed:  ['', Validators.required],
  });

  // ── Self-assessments (manager view) ──────────────────────────────────────
  allSelfAssessments      = signal<SelfAssessmentItem[]>([]);
  selfAssessmentsPanel    = signal(false);
  saStatusFilter          = signal('All');
  saActionLoading         = signal<number | null>(null);

  get filteredSelfAssessments(): SelfAssessmentItem[] {
    const st = this.saStatusFilter();
    if (st === 'All') return this.allSelfAssessments();
    return this.allSelfAssessments().filter(sa => sa.status === st);
  }

  // ── Lifecycle ─────────────────────────────────────────────────────────────
  ngOnInit() {
    if (this.isEmployee) {
      this.loadMyGaps();
      this.loadMySelfAssessments();
      this.loadCompetencies(); // needed for self-assessment form
    } else {
      this.competencyService.getMatrix().subscribe({
        next:  data => { this.matrix = data; this.loadingMatrix.set(false); },
        error: err  => { this.matrixError.set(err?.error?.message ?? 'Failed to load matrix.'); this.loadingMatrix.set(false); }
      });
      this.loadSkillGaps();
      if (this.isHR) this.loadCompetencies();
    }

    this.subs.push(
      // Employee: reload gaps and self-assessments when something changes
      this.signalR.notificationReceived$.subscribe(ev => {
        if (ev.category === 'SkillGap') {
          if (this.isEmployee) this.loadMyGaps();
          else this.loadSkillGaps();
        }
        if (ev.category === 'Compliance' && this.isEmployee) {
          this.loadMySelfAssessments();
        }
      }),
      // Manager/HR/Admin: reload when employee submits a self-assessment
      this.signalR.dataChanged$.subscribe(ev => {
        if (ev.entity === 'SelfAssessment' && !this.isEmployee) {
          this.loadSkillGaps();
          this.refreshMatrix();
        }
      })
    );
  }

  ngOnDestroy() {
    this.subs.forEach(s => s.unsubscribe());
  }

  private loadSkillGaps() {
    this.loadingGaps.set(true);
    this.skillGapService.getAll().subscribe({
      next:  data => { this.skillGaps = data; this.loadingGaps.set(false); },
      error: err  => { this.gapsError.set(err?.error?.message ?? 'Failed to load skill gaps.'); this.loadingGaps.set(false); }
    });
  }

  private loadMyGaps() {
    this.loadingGaps.set(true);
    this.skillGapService.getByEmployee(this.myUserId).subscribe({
      next:  data => { this.myGaps = data; this.loadingGaps.set(false); },
      error: err  => { this.gapsError.set(err?.error?.message ?? 'Failed to load your gaps.'); this.loadingGaps.set(false); }
    });
  }

  private loadMySelfAssessments() {
    this.selfAssessmentsLoading.set(true);
    this.selfAssessmentService.getMine().subscribe({
      next:  data => { this.mySelfAssessments.set(data); this.selfAssessmentsLoading.set(false); },
      error: ()   => this.selfAssessmentsLoading.set(false)
    });
  }

  private loadCompetencies() {
    this.competenciesLoading.set(true);
    this.competencyService.getAll().subscribe({
      next:  data => { this.competencies.set(data); this.competenciesLoading.set(false); },
      error: ()   => this.competenciesLoading.set(false)
    });
  }

  private refreshMatrix() {
    this.competencyService.getMatrix().subscribe({ next: data => this.matrix = data, error: () => {} });
  }

  resetFilters() {
    this.employeeSearch.set('');
    this.gapLevelFilter.set('All');
    this.statusFilter.set('All');
  }

  // ── Assign Training ───────────────────────────────────────────────────────
  openAssignTraining(gap: SkillGapItem) {
    this.assignTarget.set({
      gapId:          gap.skillGapID,
      employeeId:     gap.employeeId,
      employeeName:   gap.employeeName,
      competencyName: gap.competencyName,
      gapLevel:       gap.gapLevel,
    });
    this.assignCourseId.set(null);
    this.assignResult.set(null);
    this.showAssignModal.set(true);
    if (this.assignCourses().length === 0) {
      this.assignCoursesLoading.set(true);
      this.courseService.getAll().subscribe({
        next:  data => { this.assignCourses.set(data.filter(c => c.status)); this.assignCoursesLoading.set(false); },
        error: ()   => this.assignCoursesLoading.set(false)
      });
    }
  }

  closeAssignModal() {
    this.showAssignModal.set(false);
    this.assignTarget.set(null);
    this.assignResult.set(null);
    this.assignCourseId.set(null);
  }

  submitAssignTraining() {
    const target   = this.assignTarget();
    const courseId = this.assignCourseId();
    if (!target || !courseId) return;
    this.assignSubmitting.set(true);

    // 1) Update gap status to InProgress in backend
    this.skillGapService.assignTraining(target.gapId, { courseId }).subscribe({
      next: updatedGap => {
        // Update in local list
        this.skillGaps = this.skillGaps.map(g =>
          g.skillGapID === updatedGap.skillGapID ? updatedGap : g
        );
        // 2) Enroll the employee
        this.enrollmentService.bulkEnroll(courseId, [target.employeeId]).subscribe({
          next: (result: BulkEnrollResult) => {
            this.assignResult.set(result);
            this.assignSubmitting.set(false);
          },
          error: err => {
            this.showToast(err?.error?.message ?? 'Enrollment failed.', 'error');
            this.assignSubmitting.set(false);
          }
        });
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Training assignment failed.', 'error');
        this.assignSubmitting.set(false);
      }
    });
  }

  // ── Close Gap ─────────────────────────────────────────────────────────────
  openCloseGap(gap: SkillGapItem) {
    this.gapToClose.set(gap);
    this.closeGapForm.reset({ closureNote: '' });
    this.showCloseGapModal.set(true);
  }

  closeCloseGapModal() {
    this.showCloseGapModal.set(false);
    this.gapToClose.set(null);
  }

  confirmCloseGap() {
    const gap = this.gapToClose();
    if (!gap) return;
    this.closeGapLoading.set(true);
    const { closureNote } = this.closeGapForm.value as any;
    this.skillGapService.closeGap(gap.skillGapID, { closureNote: closureNote || '' }).subscribe({
      next: updated => {
        this.skillGaps = this.skillGaps.map(g => g.skillGapID === updated.skillGapID ? updated : g);
        this.closeCloseGapModal();
        this.closeGapLoading.set(false);
        this.showToast('Gap marked as closed.', 'success');
        this.refreshMatrix();
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to close gap.', 'error');
        this.closeGapLoading.set(false);
      }
    });
  }

  // ── Competency CRUD ───────────────────────────────────────────────────────
  openCreateCompetency() {
    this.createCompetencyForm.reset({ name: '', description: '', level: 'Beginner' });
    this.showCreateCompetencyModal.set(true);
  }

  closeCreateCompetency() { this.showCreateCompetencyModal.set(false); }

  submitCreateCompetency() {
    if (this.createCompetencyForm.invalid) { this.createCompetencyForm.markAllAsTouched(); return; }
    this.createCompetencyLoading.set(true);
    const { name, description, level } = this.createCompetencyForm.value as any;
    this.competencyService.create({ name, description: description ?? '', level }).subscribe({
      next: item => {
        this.competencies.update(list => [...list, item]);
        this.closeCreateCompetency();
        this.createCompetencyLoading.set(false);
        this.showToast('Competency created!', 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to create competency.', 'error');
        this.createCompetencyLoading.set(false);
      }
    });
  }

  openEditCompetency(c: CompetencyItem) {
    this.editingCompetency.set(c);
    this.editCompetencyForm.patchValue({ name: c.name, description: c.description ?? '', level: c.level });
  }

  closeEditCompetency() {
    this.editingCompetency.set(null);
    this.editCompetencyForm.reset({ level: 'Beginner' });
  }

  submitEditCompetency() {
    if (this.editCompetencyForm.invalid) { this.editCompetencyForm.markAllAsTouched(); return; }
    const c = this.editingCompetency();
    if (!c) return;
    this.editCompetencyLoading.set(true);
    const { name, description, level } = this.editCompetencyForm.value as any;
    this.competencyService.update(c.competencyId, { name, description: description ?? '', level }).subscribe({
      next: () => {
        this.competencies.update(list => list.map(x =>
          x.competencyId === c.competencyId ? { ...x, name, description: description ?? '', level } : x
        ));
        this.closeEditCompetency();
        this.editCompetencyLoading.set(false);
        this.showToast('Competency updated!', 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to update competency.', 'error');
        this.editCompetencyLoading.set(false);
      }
    });
  }

  openDeleteCompetency(c: CompetencyItem) {
    this.competencyToDelete.set(c);
    this.showDeleteCompetencyModal.set(true);
  }

  closeDeleteCompetency() {
    this.showDeleteCompetencyModal.set(false);
    this.competencyToDelete.set(null);
  }

  confirmDeleteCompetency() {
    const c = this.competencyToDelete();
    if (!c) return;
    this.deleteCompetencyLoading.set(true);
    this.competencyService.delete(c.competencyId).subscribe({
      next: () => {
        this.competencies.update(list => list.filter(x => x.competencyId !== c.competencyId));
        this.closeDeleteCompetency();
        this.deleteCompetencyLoading.set(false);
        this.showToast('Competency deleted.', 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to delete competency.', 'error');
        this.deleteCompetencyLoading.set(false);
      }
    });
  }

  // ── Skill Gap create ──────────────────────────────────────────────────────
  openCreateGap() {
    this.createGapForm.reset({ gapLevel: 'Low', dateIdentified: new Date().toISOString().split('T')[0] });
    this.showCreateGapModal.set(true);
    if (this.employees().length === 0) {
      this.employeesLoading.set(true);
      this.userService.getAll().subscribe({
        next: data => { this.employees.set(data.filter(u => u.roleName === 'Employee')); this.employeesLoading.set(false); },
        error: ()  => this.employeesLoading.set(false)
      });
    }
    if (this.competencies().length === 0) this.loadCompetencies();
  }

  closeCreateGap() { this.showCreateGapModal.set(false); }

  submitCreateGap() {
    if (this.createGapForm.invalid) { this.createGapForm.markAllAsTouched(); return; }
    this.createGapLoading.set(true);
    const { employeeId, competencyId, gapLevel, dateIdentified } = this.createGapForm.value as any;
    this.skillGapService.create({ employeeId: +employeeId, competencyId: +competencyId, gapLevel, dateIdentified }).subscribe({
      next: item => {
        this.skillGaps = [...this.skillGaps, item];
        this.closeCreateGap();
        this.createGapLoading.set(false);
        this.showToast('Skill gap added!', 'success');
        this.refreshMatrix();
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to add skill gap.', 'error');
        this.createGapLoading.set(false);
      }
    });
  }

  // ── Skill Gap delete ──────────────────────────────────────────────────────
  openDeleteGap(gap: SkillGapItem) {
    this.gapToDelete.set(gap);
    this.showDeleteGapModal.set(true);
  }

  closeDeleteGap() {
    this.showDeleteGapModal.set(false);
    this.gapToDelete.set(null);
  }

  confirmDeleteGap() {
    const gap = this.gapToDelete();
    if (!gap) return;
    this.deleteGapLoading.set(true);
    this.skillGapService.delete(gap.skillGapID).subscribe({
      next: () => {
        this.skillGaps = this.skillGaps.filter(g => g.skillGapID !== gap.skillGapID);
        this.closeDeleteGap();
        this.deleteGapLoading.set(false);
        this.showToast('Skill gap deleted.', 'success');
        this.refreshMatrix();
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to delete skill gap.', 'error');
        this.deleteGapLoading.set(false);
      }
    });
  }

  // ── Self-assessment (Employee submits) ────────────────────────────────────
  openSelfAssessment() {
    this.selfAssessmentForm.reset({ selfRatedLevel: 'Beginner', dateAssessed: new Date().toISOString().split('T')[0] });
    this.showSelfAssessmentModal.set(true);
    if (this.enrolledCompetencies().length === 0) {
      this.enrolledCompLoading.set(true);
      this.competencyService.getForEmployee().subscribe({
        next:  data => { this.enrolledCompetencies.set(data); this.enrolledCompLoading.set(false); },
        error: ()   => this.enrolledCompLoading.set(false)
      });
    }
  }

  closeSelfAssessmentModal() { this.showSelfAssessmentModal.set(false); }

  submitSelfAssessment() {
    if (this.selfAssessmentForm.invalid) { this.selfAssessmentForm.markAllAsTouched(); return; }
    this.selfAssessmentLoading.set(true);
    const { competencyId, selfRatedLevel, notes, dateAssessed } = this.selfAssessmentForm.value as any;
    const payload: CreateSelfAssessmentRequest = {
      competencyId: +competencyId, selfRatedLevel, notes: notes || undefined, dateAssessed
    };
    this.selfAssessmentService.submit(payload).subscribe({
      next: item => {
        this.mySelfAssessments.update(list => [item, ...list]);
        this.closeSelfAssessmentModal();
        this.selfAssessmentLoading.set(false);
        this.showToast('Self-assessment submitted!', 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to submit self-assessment.', 'error');
        this.selfAssessmentLoading.set(false);
      }
    });
  }

  // ── Self-assessment panel (Manager/HR view) ───────────────────────────────
  toggleSelfAssessmentsPanel() {
    const open = !this.selfAssessmentsPanel();
    this.selfAssessmentsPanel.set(open);
    if (open && this.allSelfAssessments().length === 0) {
      this.selfAssessmentService.getAll().subscribe({
        next: data => this.allSelfAssessments.set(data),
        error: ()  => {}
      });
    }
  }

  acknowledgeSelfAssessment(sa: SelfAssessmentItem) {
    this.saActionLoading.set(sa.selfAssessmentID);
    this.selfAssessmentService.acknowledge(sa.selfAssessmentID).subscribe({
      next: updated => {
        this.allSelfAssessments.update(list => list.map(x => x.selfAssessmentID === updated.selfAssessmentID ? updated : x));
        this.saActionLoading.set(null);
        this.showToast('Self-assessment acknowledged.', 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to acknowledge.', 'error');
        this.saActionLoading.set(null);
      }
    });
  }

  convertToGap(sa: SelfAssessmentItem) {
    this.saActionLoading.set(sa.selfAssessmentID);
    this.selfAssessmentService.convertToGap(sa.selfAssessmentID).subscribe({
      next: ({ selfAssessment, createdGap }) => {
        this.allSelfAssessments.update(list => list.map(x => x.selfAssessmentID === selfAssessment.selfAssessmentID ? selfAssessment : x));
        this.skillGaps = [...this.skillGaps, createdGap];
        this.saActionLoading.set(null);
        this.showToast(`Gap created for ${selfAssessment.employeeName}.`, 'success');
        this.refreshMatrix();
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to convert to gap.', 'error');
        this.saActionLoading.set(null);
      }
    });
  }

  // ── Helpers ───────────────────────────────────────────────────────────────
  showToast(msg: string, type: 'success' | 'error') {
    this.toast.set(msg); this.toastType.set(type);
    setTimeout(() => this.toast.set(''), 3500);
  }

  todayIso() { return new Date().toISOString().split('T')[0]; }

  gapStatusClass(status: string): string {
    return status === 'Closed' ? 'text-success' : status === 'InProgress' ? 'text-primary' : 'text-warning';
  }

  saStatusClass(status: string): string {
    return status === 'ConvertedToGap' ? 'text-danger' : status === 'Acknowledged' ? 'text-success' : 'text-warning';
  }
}
