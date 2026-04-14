import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { TokenKey } from './auth.interceptor';

export interface TokenResponse {
  accessToken: string;
  expiresAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  demoLogin(): Observable<TokenResponse> {
    return this.http.post<TokenResponse>('/api/auth/demo-token', {}).pipe(
      tap((r) => localStorage.setItem(TokenKey, r.accessToken))
    );
  }

  adminDemoLogin(): Observable<TokenResponse> {
    return this.http.post<TokenResponse>('/api/auth/admin-demo-token', {}).pipe(
      tap((r) => localStorage.setItem(TokenKey, r.accessToken))
    );
  }

  logout(): void {
    localStorage.removeItem(TokenKey);
  }

  isLoggedIn(): boolean {
    return !!localStorage.getItem(TokenKey);
  }
}
