import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/services/auth-service';
import { ClientCorrelationService } from '../../core/services/client-correlation-service';
import { SessionStore } from '../../core/stores/session-store';
import { Home } from './home';

describe('Home Google return', () => {
  const session = { load: vi.fn(), currentUser: vi.fn() };
  const auth = { getPendingSession: vi.fn() };
  const router = { navigateByUrl: vi.fn() };
  const correlation = { startAction: vi.fn(), getOrStartAction: vi.fn(), getClientActionId: vi.fn(), completeAction: vi.fn() };

  beforeEach(() => {
    vi.clearAllMocks();
    sessionStorage.clear();
    correlation.getOrStartAction.mockReturnValue('action');
    correlation.getClientActionId.mockReturnValue('action');
    TestBed.configureTestingModule({ providers: [
      { provide: SessionStore, useValue: session },
      { provide: AuthService, useValue: auth },
      { provide: Router, useValue: router },
      { provide: ClientCorrelationService, useValue: correlation },
    ] });
  });

  it('restores pending roles after a Google return', async () => {
    sessionStorage.setItem('RRMS_GOOGLE_LOGIN', '1');
    session.load.mockResolvedValue(false);
    const roles = [{ code: 'TENANT', displayName: 'Người thuê' }];
    auth.getPendingSession.mockReturnValue(of({ state: 'ROLE_SELECTION_REQUIRED', eligibleRoles: roles }));
    router.navigateByUrl.mockResolvedValue(true);
    TestBed.createComponent(Home).componentInstance.ngOnInit();
    await vi.waitFor(() => expect(correlation.completeAction).toHaveBeenCalled());
    expect(router.navigateByUrl).toHaveBeenCalledWith('/auth/login', { state: { googleRoles: roles } });
    expect(sessionStorage.getItem('RRMS_GOOGLE_LOGIN')).toBeNull();
  });

  it('finishes the action when loading pending roles fails', async () => {
    sessionStorage.setItem('RRMS_GOOGLE_LOGIN', '1');
    session.load.mockResolvedValue(false);
    auth.getPendingSession.mockReturnValue(throwError(() => new Error('failed')));
    TestBed.createComponent(Home).componentInstance.ngOnInit();
    await vi.waitFor(() => expect(correlation.completeAction).toHaveBeenCalled());
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('does not request pending roles for an authenticated user', async () => {
    sessionStorage.setItem('RRMS_GOOGLE_LOGIN', '1');
    session.load.mockResolvedValue(true);
    TestBed.createComponent(Home).componentInstance.ngOnInit();
    await vi.waitFor(() => expect(correlation.completeAction).toHaveBeenCalled());
    expect(auth.getPendingSession).not.toHaveBeenCalled();
  });
});
