import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule],
  template: `
    <h1>Admin analytics</h1>
    <p class="muted">Requires Admin role. Use “Admin demo sign-in” then load summary.</p>
    <button type="button" (click)="adminLogin()">Admin demo sign-in</button>
    <button type="button" (click)="load()" [disabled]="!auth.isLoggedIn() || busy">Refresh summary</button>
    @if (error) {
      <p>{{ error }}</p>
    }
    @if (summary) {
      <ul>
        <li>Orders (24h): {{ summary.ordersLast24h }}</li>
        <li>Revenue cents (24h): {{ summary.revenueCentsLast24h }}</li>
        <li>Analytics events (24h): {{ summary.analyticsEventsLast24h }}</li>
      </ul>
    }
  `,
  styles: [
    `
      button {
        margin-right: 0.5rem;
        margin-bottom: 0.5rem;
      }
      .muted {
        color: #64748b;
      }
    `
  ]
})
export class AdminPageComponent {
  private readonly http = inject(HttpClient);
  readonly auth = inject(AuthService);

  summary: {
    ordersLast24h: number;
    revenueCentsLast24h: number;
    analyticsEventsLast24h: number;
  } | null = null;
  error: string | null = null;
  busy = false;

  adminLogin(): void {
    this.auth.adminDemoLogin().subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Admin login failed')
    });
  }

  load(): void {
    this.busy = true;
    this.error = null;
    this.http.get<any>('/api/admin/summary').subscribe({
      next: (s) => {
        this.summary = s;
        this.busy = false;
      },
      error: (e) => {
        this.busy = false;
        this.error = e.status === 403 ? 'Forbidden' : 'Failed to load';
      }
    });
  }
}
