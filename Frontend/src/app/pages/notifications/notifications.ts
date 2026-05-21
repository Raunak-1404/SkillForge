import { Component, inject, OnInit, OnDestroy, signal, computed } from '@angular/core';
import { Subscription } from 'rxjs';
import { NotificationService } from '../../core/services/notification.service';
import { SignalRService } from '../../core/services/signalr.service';
import { SfNotification } from '../../core/models';
import { SharedModule } from '../../shared/shared.module';

type FilterMode = 'Category' | 'Status';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './notifications.html',
})
export class NotificationsComponent implements OnInit, OnDestroy {
  private svc     = inject(NotificationService);
  private signalR = inject(SignalRService);
  private subs: Subscription[] = [];

  allNotifications = signal<SfNotification[]>([]);
  loading = signal(true);
  apiError = signal('');
  toast = signal('');
  markingId = signal<number | null>(null);

  // Filter mode — how the user wants to filter
  filterMode = signal<FilterMode>('Category');

  // Active filter values
  activeCategory = signal('All');
  activeStatus   = signal('Unread');

  readonly filterModes: FilterMode[]   = ['Category', 'Status'];
  readonly categories = ['All', 'Certification', 'Enrollment', 'Assessment', 'Report', 'SkillGap', 'Compliance', 'Audit'];
  readonly statuses   = ['Unread', 'Read', 'All'];

  readonly notifications = computed(() => this.allNotifications());

  ngOnInit() {
    this.fetchByCategory();
    // Auto-refresh list when a new notification arrives
    this.subs.push(
      this.signalR.notificationReceived$.subscribe(() => this.fetchByCategory())
    );
  }

  ngOnDestroy() {
    this.subs.forEach(s => s.unsubscribe());
  }

  onFilterModeChange(mode: FilterMode) {
    this.filterMode.set(mode);
    if (mode === 'Category') {
      this.activeStatus.set('Unread');
      this.fetchByCategory(this.activeCategory());
    }
    if (mode === 'Status') {
      this.activeCategory.set('All');
      this.fetchByStatus(this.activeStatus());
    }
  }

  selectCategory(cat: string) {
    this.activeCategory.set(cat);
    this.fetchByCategory(cat);
  }

  selectStatus(status: string) {
    this.activeStatus.set(status);
    this.fetchByStatus(status);
  }

  fetchByCategory(category?: string) {
    this.loading.set(true);
    this.apiError.set('');
    const cat = category ?? this.activeCategory();
    this.svc.getAll(cat === 'All' ? undefined : cat).subscribe({
      next: data => {
        this.allNotifications.set(Array.isArray(data) ? data : []);
        this.loading.set(false);
      },
      error: err => {
        this.apiError.set(err?.error?.message ?? 'Failed to load notifications.');
        this.loading.set(false);
      }
    });
  }

  fetchByStatus(status: string) {
    this.loading.set(true);
    this.apiError.set('');
    if (status === 'Read') {
      this.svc.getRead().subscribe({
        next: data => {
          this.allNotifications.set(Array.isArray(data) ? data : []);
          this.loading.set(false);
        },
        error: err => {
          this.apiError.set(err?.error?.message ?? 'Failed to load notifications.');
          this.loading.set(false);
        }
      });
    } else if (status === 'Unread') {
      this.svc.getAll().subscribe({
        next: data => {
          this.allNotifications.set(Array.isArray(data) ? data : []);
          this.loading.set(false);
        },
        error: err => {
          this.apiError.set(err?.error?.message ?? 'Failed to load notifications.');
          this.loading.set(false);
        }
      });
    } else {
      // 'All' — fetch both and merge
      this.svc.getAll().subscribe({
        next: unread => {
          this.svc.getRead().subscribe({
            next: read => {
              const merged = [...unread, ...read].sort(
                (a, b) => new Date(b.createdDate).getTime() - new Date(a.createdDate).getTime()
              );
              this.allNotifications.set(merged);
              this.loading.set(false);
            },
            error: err => {
              this.apiError.set(err?.error?.message ?? 'Failed to load notifications.');
              this.loading.set(false);
            }
          });
        },
        error: err => {
          this.apiError.set(err?.error?.message ?? 'Failed to load notifications.');
          this.loading.set(false);
        }
      });
    }
  }

  markRead(id: number) {
    this.markingId.set(id);
    this.svc.markAsRead(id).subscribe({
      next: () => {
        const wasUnread = this.allNotifications().find(n => n.notificationId === id)?.status?.toLowerCase() === 'unread';
        setTimeout(() => {
          this.allNotifications.update(list => list.filter(n => n.notificationId !== id));
          this.markingId.set(null);
        }, 300);
        if (wasUnread) this.svc.decrementUnread();
        this.showToast('Notification marked as read.');
      },
      error: err => {
        this.showToast(err?.error?.message ?? 'Failed to mark as read.');
        this.markingId.set(null);
      }
    });
  }

  private showToast(msg: string) {
    this.toast.set(msg);
    setTimeout(() => this.toast.set(''), 3000);
  }

  get unreadCount() { return this.allNotifications().filter(n => n.status?.toLowerCase() === 'unread').length; }

  categoryIcon(cat: string): string {
    const map: Record<string, string> = {
      'All':           'bi-grid',
      'Certification': 'bi-patch-check',
      'Enrollment':    'bi-person-check',
      'Assessment':    'bi-clipboard-check',
      'Report':        'bi-graph-up',
      'SkillGap':      'bi-bar-chart-steps',
      'Compliance':    'bi-shield-check',
      'Audit':         'bi-journal-text',
    };
    return map[cat] ?? 'bi-tag';
  }
}
