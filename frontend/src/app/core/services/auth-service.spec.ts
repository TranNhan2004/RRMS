import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_AUTH_ERROR_HANDLING } from '../utils/auth';
import { AuthService } from './auth-service';
import { ClientCorrelationService } from './client-correlation-service';
import { UserService } from './user-service';

describe('authentication and user services', () => {
  let http: HttpTestingController;
  let correlation: ClientCorrelationService;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    correlation = TestBed.inject(ClientCorrelationService);
  });

  afterEach(() => {
    http.verify();
    sessionStorage.clear();
  });

  it('skips global auth error handling only for anonymous endpoints', () => {
    const service = TestBed.inject(AuthService);
    service.register({ stage: 'INITIATE', email: 'alice@example.com' }).subscribe();
    service.verifyEmail({ token: 'token' }).subscribe();
    service.login({ identity: 'alice', password: 'password' }).subscribe();
    service.getPendingSession().subscribe();
    service.selectRole({ roleCode: 'Tenant' }).subscribe();
    service.getSessions().subscribe();

    for (const endpoint of [
      'register',
      'verify-email',
      'login',
      'pending-session',
      'select-role',
    ]) {
      const request = http.expectOne(`auth/${endpoint}`);
      expect(request.request.context.get(SKIP_AUTH_ERROR_HANDLING)).toBe(true);
      request.flush({});
    }
    const protectedRequest = http.expectOne('auth/sessions');
    expect(protectedRequest.request.context.get(SKIP_AUTH_ERROR_HANDLING)).toBe(false);
    protectedRequest.flush([]);
  });

  it('keeps one caller-owned action across a batch of requests', () => {
    const service = TestBed.inject(AuthService);
    const request = { identity: 'alice', password: 'password' };
    const actionId = correlation.startAction();
    service.login(request).subscribe();
    const call = http.expectOne('auth/login');
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual(request);
    call.flush({
      state: 'AUTHENTICATED',
      userId: null,
      userName: null,
      activeRole: null,
      pendingExpiresAt: null,
      eligibleRoles: null,
    });
    expect(correlation.getClientActionId()).toBe(actionId);
    TestBed.inject(UserService).getCurrentUser().subscribe();
    http.expectOne('users/me').flush({});
    expect(correlation.getClientActionId()).toBe(actionId);
    correlation.completeAction();
  });

  it('preserves a caller-owned action when updating the user name fails', () => {
    const actionId = correlation.startAction();
    TestBed.inject(UserService)
      .setUserName({ userName: 'alice' })
      .subscribe({ error: () => {} });
    const call = http.expectOne('users/me/user-name');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body).toEqual({ userName: 'alice' });
    call.flush({}, { status: 409, statusText: 'Conflict' });
    expect(correlation.getClientActionId()).toBe(actionId);
    correlation.completeAction();
  });

  it('posts the user list filter and returns roles', () => {
    const request = {
      currentPage: 1,
      itemsPerPage: 20,
      filterCriteria: [],
      sortFields: [{ fieldName: 'userName', isAscending: true }],
    };
    let roles: { code: string; displayName: string }[] = [];
    TestBed.inject(UserService)
      .getUsers(request)
      .subscribe((result) => {
        roles = result.items[0].roles;
      });
    const call = http.expectOne('users/search');
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual(request);
    call.flush({
      items: [
        {
          userName: 'alice',
          email: 'alice@example.com',
          firstName: null,
          lastName: null,
          status: 'ACTIVE',
          roles: [{ code: 'Admin', displayName: 'Quản trị viên' }],
          sex: null,
          birthDate: null,
        },
      ],
      currentPage: 1,
      itemsPerPage: 20,
      totalItems: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    });
    expect(roles).toEqual([{ code: 'Admin', displayName: 'Quản trị viên' }]);
  });

  it('posts logout', () => {
    const service = TestBed.inject(AuthService);
    service.logout().subscribe();
    const call = http.expectOne('auth/logout');
    expect(call.request.method).toBe('POST');
    call.flush(null, { status: 204, statusText: 'No Content' });
  });
});
