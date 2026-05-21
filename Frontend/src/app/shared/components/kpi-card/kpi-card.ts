import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-kpi-card',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="sf-card h-100 fade-in" style="position:relative;overflow:hidden;padding:20px;">

      <!-- Decorative glow blob -->
      <div style="
        position:absolute;top:-30px;right:-30px;
        width:100px;height:100px;border-radius:50%;
        background:radial-gradient(circle, rgba(34,211,238,.08) 0%, transparent 70%);
        pointer-events:none;">
      </div>

      <!-- Icon circle -->
      <div style="
        width:44px;height:44px;border-radius:12px;
        background:linear-gradient(135deg,rgba(34,211,238,.15),rgba(167,139,250,.1));
        border:1px solid rgba(34,211,238,.2);
        display:flex;align-items:center;justify-content:center;
        margin-bottom:14px;
        box-shadow:0 0 14px rgba(34,211,238,.12);">
        <i class="bi {{ icon }}" style="font-size:18px;color:var(--sf-primary);"></i>
      </div>

      <!-- Label -->
      <p style="
        font-size:11px;font-weight:600;
        letter-spacing:0.08em;text-transform:uppercase;
        color:var(--sf-muted);margin:0 0 6px;">
        {{ title }}
      </p>

      <!-- Value -->
      <div style="
        font-size:32px;font-weight:800;line-height:1;
        letter-spacing:-0.04em;margin-bottom:6px;
        background:linear-gradient(135deg,var(--sf-primary),var(--sf-accent));
        -webkit-background-clip:text;-webkit-text-fill-color:transparent;
        background-clip:text;">
        {{ value }}
      </div>

      <!-- Subtitle -->
      <p style="font-size:12px;color:var(--sf-muted);margin:0;">{{ subtitle }}</p>

      <!-- Trend -->
      <div *ngIf="trend" style="margin-top:14px;">
        <span style="
          display:inline-flex;align-items:center;gap:4px;
          padding:3px 10px;border-radius:6px;
          font-size:11.5px;font-weight:600;"
          [style.background]="trendUp ? 'rgba(16,185,129,.14)' : 'rgba(239,68,68,.14)'"
          [style.color]="trendUp ? 'var(--sf-success)' : 'var(--sf-danger)'"
          [style.border]="trendUp ? '1px solid rgba(16,185,129,.28)' : '1px solid rgba(239,68,68,.28)'">
          <i class="bi" [ngClass]="trendUp ? 'bi-arrow-up-right' : 'bi-arrow-down-right'"></i>
          {{ trend }}
        </span>
      </div>

    </div>
  `
})
export class KpiCardComponent {
  @Input() title = '';
  @Input() value: string | number = '';
  @Input() subtitle = '';
  @Input() icon = 'bi-graph-up';
  @Input() trend = '';
  @Input() trendUp = true;
}
