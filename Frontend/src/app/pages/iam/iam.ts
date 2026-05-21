import { Component, inject, OnInit, OnDestroy, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { FormBuilder, Validators } from '@angular/forms';
import { UserService } from '../../core/services/user.service';
import { ProfileUpdateRequestService } from '../../core/services/profile-update-request.service';
import { SignalRService } from '../../core/services/signalr.service';
import { User, ProfileUpdateRequest } from '../../core/models';
import { SharedModule } from '../../shared/shared.module';

@Component({
  selector: 'app-iam',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './iam.html',
})
export class IamComponent implements OnInit, OnDestroy {
  private svc        = inject(UserService);
  private requestSvc = inject(ProfileUpdateRequestService);
  private fb         = inject(FormBuilder);
  private signalR    = inject(SignalRService);
  private subs: Subscription[] = [];

  users = signal<User[]>([]);
  loading = signal(true);
  search = signal('');
  toast = signal('');
  toastType = signal<'success' | 'error'>('success');

  selectedUser = signal<User | null>(null);
  showEditModal = signal(false);
  editStatus = signal('true');
  updateLoading = signal(false);

  deactivateLoading = signal<number | null>(null);

  showCreateModal = signal(false);
  createLoading = signal(false);

  createForm = this.fb.group({
    name:     ['', [Validators.required, Validators.maxLength(50)]],
    email:    ['', [Validators.required, Validators.email]],
    role:     ['Employee', Validators.required],
    phone:    ['', [Validators.required, Validators.pattern(/^\d{10}$/)]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  readonly creatableRoles = ['Employee', 'Trainer', 'HR'] as const;

  rolePermissions = [
    { role: 'Employee', cap: 'Enroll, attend, take assessments' },
    { role: 'Trainer', cap: 'Create courses, manage assessments' },
    { role: 'Manager', cap: 'Assign training, view team progress' },
    { role: 'HR', cap: 'Compliance, audits, reports' },
    { role: 'Admin', cap: 'Configure catalogs, users, workflows' },
  ];

  ngOnInit() {
    this.loadUsers();
    // Reload user list when another admin creates/updates/deletes a user
    this.subs.push(
      this.signalR.dataChanged$.subscribe(ev => {
        if (ev.entity === 'User') this.loadUsers();
      })
    );
  }

  ngOnDestroy() {
    this.subs.forEach(s => s.unsubscribe());
  }

  private loadUsers() {
    this.loading.set(true);
    this.svc.getAll().subscribe({
      next: data => { this.users.set(data); this.loading.set(false); },
      error: () => this.loading.set(false)
    });
  }

  get filtered() {
    const q = this.search().toLowerCase();
    return q ? this.users().filter(u => u.userName.toLowerCase().includes(q) || u.email.toLowerCase().includes(q)) : this.users();
  }

  openCreate() { this.showCreateModal.set(true); }
  closeCreate() {
    this.showCreateModal.set(false);
    this.createForm.reset({ role: 'Employee' });
  }

  submitCreate() {
    if (this.createForm.invalid) { this.createForm.markAllAsTouched(); return; }
    this.createLoading.set(true);
    const { name, email, role, phone, password } = this.createForm.value as any;
    this.svc.create({ name, email, role, phone, password }).subscribe({
      next: () => {
        this.closeCreate();
        this.showToast('User created successfully!', 'success');
        this.createLoading.set(false);
        this.svc.getAll().subscribe({ next: data => this.users.set(data), error: () => {} });
      },
      error: err => {
        const msg = err?.error?.message ?? 'Failed to create user.';
        this.showToast(msg, 'error');
        this.createLoading.set(false);
      }
    });
  }

  openEdit(user: User) {
    this.selectedUser.set(user);
    this.editStatus.set(user.status ? 'true' : 'false');
    this.showEditModal.set(true);
  }

  closeEdit() {
    this.showEditModal.set(false);
    this.selectedUser.set(null);
  }

  submitUpdate() {
    const user = this.selectedUser();
    if (!user) return;
    this.updateLoading.set(true);
    const newStatus = this.editStatus() === 'true';
    this.svc.updateStatus(user.userID, newStatus).subscribe({
      next: () => {
        this.users.update(list =>
          list.map(u => u.userID === user.userID ? { ...u, status: newStatus } : u)
        );
        this.closeEdit();
        this.updateLoading.set(false);
        this.showToast('User status updated successfully!', 'success');
      },
      error: err => {
        const msg = err?.error?.message ?? 'Failed to update user status.';
        this.showToast(msg, 'error');
        this.updateLoading.set(false);
      }
    });
  }

  deactivateUser(user: User) {
    this.deactivateLoading.set(user.userID);
    this.svc.updateStatus(user.userID, false).subscribe({
      next: () => {
        this.users.update(list =>
          list.map(u => u.userID === user.userID ? { ...u, status: false } : u)
        );
        this.deactivateLoading.set(null);
        this.showToast(`${user.userName} has been set to inactive.`, 'success');
      },
      error: err => {
        const msg = err?.error?.message ?? 'Failed to deactivate user.';
        this.showToast(msg, 'error');
        this.deactivateLoading.set(null);
      }
    });
  }

  showToast(msg: string, type: 'success' | 'error') {
    this.toast.set(msg);
    this.toastType.set(type);
    setTimeout(() => this.toast.set(''), 3000);
  }

  // ── Profile Update Requests ───────────────────────────────────────────────
  profileRequests        = signal<ProfileUpdateRequest[]>([]);
  profileRequestsLoading = signal(false);
  showProfileRequests    = signal(false);
  reviewingRequestId     = signal<number | null>(null);

  // Inline rejection note
  rejectNoteById         = signal<Record<number, string>>({});

  toggleProfileRequests() {
    const open = !this.showProfileRequests();
    this.showProfileRequests.set(open);
    if (open) this.loadProfileRequests();
  }

  private loadProfileRequests() {
    this.profileRequestsLoading.set(true);
    this.requestSvc.getPending().subscribe({
      next: data => { this.profileRequests.set(data); this.profileRequestsLoading.set(false); },
      error: ()  => this.profileRequestsLoading.set(false)
    });
  }

  reviewProfileRequest(req: ProfileUpdateRequest, approve: boolean) {
    this.reviewingRequestId.set(req.requestID);
    const note = approve ? undefined : (this.rejectNoteById()[req.requestID] || undefined);
    this.requestSvc.review(req.requestID, approve, note).subscribe({
      next: res => {
        this.profileRequests.update(list => list.filter(r => r.requestID !== req.requestID));
        this.reviewingRequestId.set(null);
        if (approve) {
          // Reflect the name change in the local user list immediately
          this.users.update(list => list.map(u =>
            u.userID === req.userID
              ? { ...u,
                  userName: req.requestedName  ?? u.userName,
                  phone:    req.requestedPhone ?? u.phone }
              : u
          ));
        }
        this.showToast(res.message, 'success');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to review request.', 'error');
        this.reviewingRequestId.set(null);
      }
    });
  }

  setRejectNote(requestId: number, note: string) {
    this.rejectNoteById.update(map => ({ ...map, [requestId]: note }));
  }
}
