import { computed, inject, Injectable, signal } from '@angular/core';

import { HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SessionState } from '../models/auth';
import { CsrfService } from '../services/csrf-service';
import { UserService } from '../services/user-service';

@Injectable({
  providedIn: 'root',
})
export class SessionStore {
  private readonly userService = inject(UserService);
  private readonly csrfService = inject(CsrfService);

  private readonly _state = signal<SessionState>({
    status: 'unknown',
    user: null,
  });

  // Public selectors

  readonly state = this._state.asReadonly();

  readonly status = computed(() => this._state().status);

  readonly isInitialized = computed(() => this.status() !== 'unknown');

  readonly isAuthenticated = computed(() => this.status() === 'authenticated');

  readonly currentUser = computed(() => this._state().user ?? null);

  // Request lifecycle

  private pendingRequest: Promise<boolean> | null = null;
  private revision = 0;

  // Actions

  load(force = false): Promise<boolean> {
    if (this.pendingRequest) {
      return this.pendingRequest;
    }

    if (!force && this.isInitialized()) {
      return Promise.resolve(this.isAuthenticated());
    }

    const revision = this.revision;

    this.pendingRequest = this.fetchSession(revision).finally(() => {
      if (revision === this.revision) {
        this.pendingRequest = null;
      }
    });

    return this.pendingRequest;
  }

  private async fetchSession(revision: number): Promise<boolean> {
    try {
      if (environment.local) {
        await firstValueFrom(this.csrfService.getCsrf());
      }

      const currentUser = await firstValueFrom(this.userService.getCurrentUser());

      if (revision !== this.revision) {
        return this.isAuthenticated();
      }

      this._state.set({
        status: 'authenticated',
        user: currentUser,
      });

      return true;
    } catch (error) {
      if (revision !== this.revision) {
        return this.isAuthenticated();
      }

      if (error instanceof HttpErrorResponse && error.status === 401) {
        this._state.set({
          status: 'anonymous',
          user: null,
        });

        return false;
      }

      throw error;
    }
  }

  hasRole(role: string): boolean {
    return this.currentUser()?.activeRoleCode === role;
  }

  clear(): void {
    this.revision++;
    this.pendingRequest = null;

    this._state.set({
      status: 'anonymous',
      user: null,
    });
  }

  reset(): void {
    this.revision++;
    this.pendingRequest = null;

    this._state.set({
      status: 'unknown',
      user: null,
    });
  }
}
