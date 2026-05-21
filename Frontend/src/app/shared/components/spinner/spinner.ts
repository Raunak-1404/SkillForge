import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-spinner',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="sf-spinner-wrap">
      <div class="sf-spinner"></div>
      <span style="font-size:12px;color:var(--sf-muted);letter-spacing:0.06em;text-transform:uppercase;font-weight:600;">Loading…</span>
    </div>
  `
})
export class SpinnerComponent {}
