import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [CommonModule],
  template: `<span [ngStyle]="badgeStyle">{{ label }}</span>`,
})
export class StatusBadgeComponent {
  @Input() status: string = '';

  get label(): string { return this.status; }

  get badgeStyle(): Record<string, string> {
    const s = (this.status ?? '').toLowerCase();

    const base: Record<string, string> = {
      display: 'inline-flex',
      alignItems: 'center',
      fontWeight: '600',
      letterSpacing: '0.04em',
      fontSize: '11px',
      padding: '3px 10px',
      borderRadius: '6px',
      whiteSpace: 'nowrap',
      lineHeight: '1.6',
    };

    if (['live', 'active', 'compliant', 'present', 'enrolled', 'scheduled', 'approved', 'completed', 'pass'].includes(s))
      return { ...base, background: 'rgba(16,185,129,.14)', color: 'var(--sf-success)', border: '1px solid rgba(16,185,129,.28)' };

    if (['draft', 'waitlist', 'pending', 'inprogress', 'in progress', 'waitlisted'].includes(s))
      return { ...base, background: 'rgba(167,139,250,.14)', color: 'var(--sf-accent)', border: '1px solid rgba(167,139,250,.28)' };

    if (['closed', 'absent', 'inactive', 'rejected', 'withdrawn'].includes(s))
      return { ...base, background: 'rgba(100,116,139,.14)', color: 'var(--sf-muted)', border: '1px solid rgba(100,116,139,.22)' };

    if (['expiring', 'mandatory', 'medium', 'open'].includes(s))
      return { ...base, background: 'rgba(245,158,11,.14)', color: 'var(--sf-warn)', border: '1px solid rgba(245,158,11,.28)' };

    if (['expired', 'failed', 'fail', 'high', 'non-compliant', 'error', 'escalated'].includes(s))
      return { ...base, background: 'rgba(239,68,68,.14)', color: 'var(--sf-danger)', border: '1px solid rgba(239,68,68,.28)' };

    // fallback — primary tint
    return { ...base, background: 'rgba(34,211,238,.12)', color: 'var(--sf-primary)', border: '1px solid rgba(34,211,238,.22)' };
  }
}
