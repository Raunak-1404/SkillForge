import { Component, inject, signal, OnInit, computed } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { UserService } from '../../core/services/user.service';
import { AuthService } from '../../core/services/auth.service';
import { ProfileUpdateRequestService } from '../../core/services/profile-update-request.service';
import { SharedModule } from '../../shared/shared.module';
import { User, ProfileUpdateRequest } from '../../core/models';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './profile.html',
})
export class ProfileComponent implements OnInit {
  private userSvc     = inject(UserService);
  private requestSvc  = inject(ProfileUpdateRequestService);
  private fb          = inject(FormBuilder);
  readonly auth       = inject(AuthService);

  profile     = signal<User | null>(null);
  loading     = signal(true);
  error       = signal<string | null>(null);
  toast       = signal('');
  toastType   = signal<'success' | 'error'>('success');

  // Edit form
  showEditForm   = signal(false);
  submitLoading  = signal(false);
  myRequest      = signal<ProfileUpdateRequest | null>(null);
  requestLoading = signal(true);

  editForm = this.fb.group({
    requestedName:  ['', [Validators.maxLength(100)]],
    requestedPhone: ['', [Validators.pattern(/^\d{10}$/)]],
  });

  get isAdmin() { return this.auth.userRole() === 'Admin'; }

  ngOnInit() {
    this.userSvc.getMe().subscribe({
      next:  user => { this.profile.set(user); this.loading.set(false); },
      error: err  => { this.error.set(err?.error?.message ?? 'Failed to load profile.'); this.loading.set(false); }
    });

    if (!this.isAdmin) {
      this.requestSvc.getMyRequest().subscribe({
        next:  req => { this.myRequest.set(req); this.requestLoading.set(false); },
        error: ()  => this.requestLoading.set(false)
      });
    }
  }

  openEdit() {
    const u = this.profile();
    this.editForm.reset({
      requestedName:  u?.userName ?? '',
      requestedPhone: u?.phone    ?? '',
    });
    this.showEditForm.set(true);
  }

  cancelEdit() {
    this.showEditForm.set(false);
    this.editForm.reset();
  }

  submitEdit() {
    if (this.editForm.invalid) { this.editForm.markAllAsTouched(); return; }

    const { requestedName, requestedPhone } = this.editForm.value;
    const dto: { requestedName?: string; requestedPhone?: string } = {};
    if (requestedName?.trim())  dto.requestedName  = requestedName.trim();
    if (requestedPhone?.trim()) dto.requestedPhone = requestedPhone.trim();

    if (!dto.requestedName && !dto.requestedPhone) {
      this.showToast('Please provide at least one field to update.', 'error');
      return;
    }

    this.submitLoading.set(true);
    this.requestSvc.submitRequest(dto).subscribe({
      next: res => {
        this.showEditForm.set(false);
        this.submitLoading.set(false);
        this.showToast(res.message, 'success');
        // Refresh pending request banner
        this.requestSvc.getMyRequest().subscribe({ next: r => this.myRequest.set(r), error: () => {} });
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to submit request.', 'error');
        this.submitLoading.set(false);
      }
    });
  }

  showToast(msg: string, type: 'success' | 'error') {
    this.toast.set(msg); this.toastType.set(type);
    setTimeout(() => this.toast.set(''), 4000);
  }

  roleIcon(role: string): string {
    const map: Record<string, string> = {
      Employee: 'bi-person',
      Trainer:  'bi-easel',
      Manager:  'bi-briefcase',
      HR:       'bi-clipboard-check',
      Admin:    'bi-shield-lock',
    };
    return map[role] ?? 'bi-person';
  }
}
