import { HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { CLIENT_ACTION_ID_HEADER } from '../constants/interceptors';
import { apiBaseUrlInterceptor } from '../interceptors/api-base-url-interceptor';
import { authInterceptor } from '../interceptors/auth-interceptor';
import { ClientCorrelationService } from '../services/client-correlation-service';
import { AuthStore } from './auth-store';
import { SessionStore } from './session-store';

describe('AuthStore', () => {
  let store: AuthStore;
  let session: SessionStore;
  let http: HttpTestingController;
  let correlation: ClientCorrelationService;
  const user = {
    id: 'id',
    userName: 'alice',
    email: 'a@example.com',
    activeRoleCode: 'TENANT',
    activeRoleName: 'Tenant',
    profile: null,
  };
  const response = {
    state: 'AUTHENTICATED',
    userId: 'id',
    userName: 'alice',
    activeRole: 'TENANT',
    pendingExpiresAt: null,
    eligibleRoles: null,
  };
  const requestFor = (endpoint: string) =>
    http.expectOne((request) => request.url.endsWith(endpoint));

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiBaseUrlInterceptor, authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    store = TestBed.inject(AuthStore);
    session = TestBed.inject(SessionStore);
    http = TestBed.inject(HttpTestingController);
    correlation = TestBed.inject(ClientCorrelationService);
  });
  afterEach(() => {
    http.verify();
    sessionStorage.clear();
  });

  it('loads the session with the same correlation ID after login', async () => {
    const result = store.login({ identity: 'alice', password: 'password' });
    const login = requestFor('/auth/login');
    const actionId = login.request.headers.get(CLIENT_ACTION_ID_HEADER);
    expect(actionId).toBeTruthy();
    expect(store.isLoggingIn()).toBe(true);
    login.flush(response);
    await Promise.resolve();
    requestFor('/csrf').flush(null);
    await Promise.resolve();
    const me = requestFor('/users/me');
    expect(me.request.headers.get(CLIENT_ACTION_ID_HEADER)).toBe(actionId);
    me.flush(user);
    await result;
    expect(session.currentUser()).toEqual(user);
    expect(correlation.getClientActionId()).toBeNull();
    expect(store.isBusy()).toBe(false);
  });

  it('returns role objects and does not load a pending session', async () => {
    const result = store.login({ identity: 'alice', password: 'password' });
    requestFor('/auth/login').flush({
      ...response,
      state: 'ROLE_SELECTION_REQUIRED',
      eligibleRoles: [{ code: 'TENANT', displayName: 'Tenant' }],
    });
    expect((await result).eligibleRoles).toEqual([{ code: 'TENANT', displayName: 'Tenant' }]);
    http.expectNone((request) => request.url.endsWith('/users/me'));
    expect(correlation.getClientActionId()).toBeNull();
  });

  it('clears action and busy state on failure', async () => {
    const result = store.login({ identity: 'alice', password: 'wrong' });
    requestFor('/auth/login').flush({}, { status: 401, statusText: 'Unauthorized' });
    await expect(result).rejects.toBeInstanceOf(HttpErrorResponse);
    expect(correlation.getClientActionId()).toBeNull();
    expect(store.isBusy()).toBe(false);
  });

  it('refreshes the session after switching roles', async () => {
    const result = store.switchRole({ roleCode: 'TENANT' });
    const call = requestFor('/auth/switch-role');
    const actionId = call.request.headers.get(CLIENT_ACTION_ID_HEADER);
    call.flush(null, { status: 204, statusText: 'No Content' });
    await Promise.resolve();
    requestFor('/csrf').flush(null);
    await Promise.resolve();
    const me = requestFor('/users/me');
    expect(me.request.headers.get(CLIENT_ACTION_ID_HEADER)).toBe(actionId);
    me.flush(user);
    await result;
    expect(session.currentUser()).toEqual(user);
  });

  it('clears the session when logout returns unauthorized', async () => {
    const result = store.logout();
    requestFor('/auth/logout').flush({}, { status: 401, statusText: 'Unauthorized' });
    await result;
    expect(session.status()).toBe('anonymous');
    expect(correlation.getClientActionId()).toBeNull();
  });

  it('clears an authenticated session on a protected unauthorized response', async () => {
    const load = session.load();
    requestFor('/csrf').flush(null);
    await Promise.resolve();
    requestFor('/users/me').flush(user);
    await load;
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const result = store.switchRole({ roleCode: 'TENANT' });
    requestFor('/auth/switch-role').flush({}, { status: 401, statusText: 'Unauthorized' });
    await expect(result).rejects.toBeInstanceOf(HttpErrorResponse);
    expect(session.status()).toBe('anonymous');
    expect(navigate).toHaveBeenCalledWith('/auth/login');
  });
});
