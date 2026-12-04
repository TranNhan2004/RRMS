import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import type {
  GoogleLinkResponse,
  LoginRequest,
  LoginResponse,
  RegistrationRequest,
  RegistrationResponse,
  SelectRoleRequest,
  SessionResponse,
  VerifyEmailRequest,
  VerifyEmailResponse,
} from '../models/auth';
import { skipAuthErrorHandling } from '../utils/auth';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly httpClient = inject(HttpClient);

  register(request: RegistrationRequest): Observable<RegistrationResponse> {
    return this.httpClient.post<RegistrationResponse>('auth/register', request, {
      context: skipAuthErrorHandling(),
    });
  }

  verifyEmail(request: VerifyEmailRequest): Observable<VerifyEmailResponse> {
    return this.httpClient.post<VerifyEmailResponse>('auth/verify-email', request, {
      context: skipAuthErrorHandling(),
    });
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.httpClient.post<LoginResponse>('auth/login', request, {
      context: skipAuthErrorHandling(),
    });
  }

  getPendingSession(): Observable<LoginResponse> {
    return this.httpClient.get<LoginResponse>('auth/pending-session', {
      context: skipAuthErrorHandling(),
    });
  }

  selectRole(request: SelectRoleRequest): Observable<LoginResponse> {
    return this.httpClient.post<LoginResponse>('auth/select-role', request, {
      context: skipAuthErrorHandling(),
    });
  }

  loginWithGoogle(): void {
    window.location.assign(`${environment.api.baseUrl.replace(/\/+$/, '')}/auth/google/login`);
  }

  linkGoogle(): Observable<GoogleLinkResponse> {
    return this.httpClient.post<GoogleLinkResponse>('auth/google/link', {});
  }

  switchRole(request: SelectRoleRequest): Observable<void> {
    return this.httpClient.post<void>('auth/switch-role', request);
  }

  logout(): Observable<void> {
    return this.httpClient.post<void>('auth/logout', {});
  }

  logoutAll(): Observable<void> {
    return this.httpClient.post<void>('auth/logout-all', {});
  }

  getSessions(): Observable<SessionResponse[]> {
    return this.httpClient.get<SessionResponse[]>('auth/sessions');
  }

  revokeSession(reference: string): Observable<void> {
    return this.httpClient.delete<void>(`auth/sessions/${encodeURIComponent(reference)}`);
  }
}
