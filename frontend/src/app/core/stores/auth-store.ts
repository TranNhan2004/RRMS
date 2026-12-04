import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';

import { AuthOperation, LoginRequest, LoginResponse, SelectRoleRequest } from '../models/auth';

import { AuthService } from '../services/auth-service';
import { ClientCorrelationService } from '../services/client-correlation-service';
import { SessionStore } from './session-store';

@Injectable({
  providedIn: 'root',
})
export class AuthStore {
  private readonly authService = inject(AuthService);
  private readonly sessionStore = inject(SessionStore);
  private readonly clientCorrelationService = inject(ClientCorrelationService);

  private readonly _operation = signal<AuthOperation>('idle');

  // Public selectors

  readonly operation = this._operation.asReadonly();

  readonly isBusy = computed(() => this.operation() !== 'idle');

  readonly isLoggingIn = computed(() => this.operation() === 'login');

  readonly isSelectingRole = computed(() => this.operation() === 'select-role');

  readonly isSwitchingRole = computed(() => this.operation() === 'switch-role');

  readonly isLoggingOut = computed(
    () => this.operation() === 'logout' || this.operation() === 'logout-all',
  );

  // Authentication operations

  login(request: LoginRequest): Promise<LoginResponse> {
    return this.runOperation('login', async () => {
      const response = await firstValueFrom(this.authService.login(request));

      if (response.state !== 'ROLE_SELECTION_REQUIRED') {
        await this.reloadSession();
      }

      return response;
    });
  }

  selectRole(request: SelectRoleRequest): Promise<LoginResponse> {
    return this.runOperation('select-role', async () => {
      const response = await firstValueFrom(this.authService.selectRole(request));

      await this.reloadSession();

      return response;
    });
  }

  switchRole(request: SelectRoleRequest): Promise<void> {
    return this.runOperation('switch-role', async () => {
      await firstValueFrom(this.authService.switchRole(request));

      await this.reloadSession();
    });
  }

  logout(): Promise<void> {
    return this.runOperation('logout', () => this.endSession(this.authService.logout()));
  }

  logoutAll(): Promise<void> {
    return this.runOperation('logout-all', () => this.endSession(this.authService.logoutAll()));
  }

  // Private methods

  private async runOperation<T>(
    operation: Exclude<AuthOperation, 'idle'>,
    action: () => Promise<T>,
  ): Promise<T> {
    if (this.isBusy()) {
      throw new Error('Authentication operation in progress.');
    }

    this._operation.set(operation);
    const actionId = this.clientCorrelationService.startAction();

    try {
      return await action();
    } finally {
      if (this.clientCorrelationService.getClientActionId() === actionId) {
        this.clientCorrelationService.completeAction();
      }
      this._operation.set('idle');
    }
  }

  private async reloadSession(): Promise<void> {
    this.sessionStore.reset();

    const authenticated = await this.sessionStore.load();

    if (!authenticated) {
      throw new Error('Failed to establish session.');
    }
  }

  private async endSession(request: Observable<void>): Promise<void> {
    try {
      await firstValueFrom(request);

      this.sessionStore.clear();
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        this.sessionStore.clear();
        return;
      }

      throw error;
    }
  }
}
