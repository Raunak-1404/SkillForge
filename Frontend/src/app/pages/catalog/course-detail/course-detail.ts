import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { CourseService } from '../../../core/services/course.service';
import { CourseDeletionRequestService } from '../../../core/services/course-deletion-request.service';
import { Course, CourseModule, CourseDeletionRequest } from '../../../core/models';
import { SharedModule } from '../../../shared/shared.module';

@Component({
  selector: 'app-course-detail',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './course-detail.html',
})
export class CourseDetailComponent implements OnInit {
  private router               = inject(Router);
  private fb                   = inject(FormBuilder);
  private auth                 = inject(AuthService);
  private courseService        = inject(CourseService);
  private deletionRequestSvc   = inject(CourseDeletionRequestService);

  get isTrainer() { return this.auth.hasRole('Trainer'); }

  course         = signal<Course | null>(null);
  modules        = signal<CourseModule[]>([]);
  modulesLoading = signal(false);
  loading        = signal(true);
  error          = signal('');
  toast          = signal('');
  toastType      = signal<'success' | 'error'>('success');

  // Deletion request
  showDeleteRequestModal = signal(false);
  deleteRequestLoading   = signal(false);
  existingRequest        = signal<CourseDeletionRequest | null>(null);
  myRequestsLoading      = signal(false);

  deleteRequestForm = this.fb.group({
    reason: ['', [Validators.required, Validators.maxLength(500)]]
  });

  get totalModuleDuration() {
    return this.modules().reduce((sum, m) => sum + m.duration, 0);
  }

  ngOnInit() {
    const nav = this.router.getCurrentNavigation();
    const stateData: Course = nav?.extras?.state?.['course'] ?? history.state?.['course'];
    if (!stateData) { this.router.navigate(['/catalog']); return; }

    this.course.set(stateData);
    this.loading.set(false);

    this.modulesLoading.set(true);
    this.courseService.getModules(stateData.courseID).subscribe({
      next:  data => { this.modules.set(data); this.modulesLoading.set(false); },
      error: ()   => this.modulesLoading.set(false)
    });

    if (this.isTrainer) {
      this.myRequestsLoading.set(true);
      this.deletionRequestSvc.getMyRequests().subscribe({
        next: reqs => {
          const found = reqs.find(r => r.courseID === stateData.courseID) ?? null;
          this.existingRequest.set(found);
          this.myRequestsLoading.set(false);
        },
        error: () => this.myRequestsLoading.set(false)
      });
    }
  }

  openDeleteRequest() {
    this.deleteRequestForm.reset();
    this.showDeleteRequestModal.set(true);
  }

  closeDeleteRequest() {
    this.showDeleteRequestModal.set(false);
  }

  submitDeleteRequest() {
    if (this.deleteRequestForm.invalid) { this.deleteRequestForm.markAllAsTouched(); return; }
    const course = this.course();
    if (!course) return;
    this.deleteRequestLoading.set(true);
    const { reason } = this.deleteRequestForm.value as any;
    this.deletionRequestSvc.requestDeletion(course.courseID, reason).subscribe({
      next: req => {
        this.existingRequest.set(req);
        this.closeDeleteRequest();
        this.deleteRequestLoading.set(false);
        this.showToast('Deletion request submitted — awaiting admin approval.', 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to submit request.', 'error');
        this.deleteRequestLoading.set(false);
      }
    });
  }

  showToast(msg: string, type: 'success' | 'error') {
    this.toast.set(msg); this.toastType.set(type);
    setTimeout(() => this.toast.set(''), 3500);
  }

  requestStatusClass(status: string) {
    return status === 'Approved' ? 'text-success' : status === 'Rejected' ? 'text-danger' : 'text-warning';
  }

  back() { this.router.navigate(['/catalog']); }
}
