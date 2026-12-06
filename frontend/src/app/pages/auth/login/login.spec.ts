import { TestBed } from '@angular/core/testing';
import { EMAIL_REGEX, PASSWORD_REGEX, USERNAME_REGEX } from '../../../core/constants/users';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth-service';
import { AuthStore } from '../../../core/stores/auth-store';
import { Login } from './login';

describe('Login', () => {
  const store = { login: vi.fn(), selectRole: vi.fn(), isBusy: () => false, isLoggingIn: () => false };

  it.each([
    ['alice123', true],
    ['alice@example.com', true],
    ['alice@', false],
    ['alice-name', false],
    ['alice@example', false],
  ])('validates identity %s according to whether it contains @', (identity, expected) => {
    expect((identity.includes('@') ? EMAIL_REGEX : USERNAME_REGEX).test(identity)).toBe(expected);
    const component = TestBed.createComponent(Login).componentInstance as any;
    component.loginForm.identity().value.set(identity);
    expect(component.loginForm.identity().valid()).toBe(expected);
  });

  it.each([
    ['Abc12345', true],
    ['Abc12345678901234567', true],
    ['Abc1234', false],
    ['Abc123456789012345678', false],
    ['Password!', true],
    ['!@#$%^&*()', true],
    ['Password_', false],
    ['mậtkhẩu123', false],
  ])('validates password %s against the allowed characters and length', (password, expected) => {
    expect(PASSWORD_REGEX.test(password)).toBe(expected);
    const component = TestBed.createComponent(Login).componentInstance as any;
    component.loginForm.password().value.set(password);
    expect(component.loginForm.password().valid()).toBe(expected);
  });

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({ imports: [Login], providers: [provideRouter([]), { provide: AuthStore, useValue: store }, { provide: AuthService, useValue: { loginWithGoogle: vi.fn() } }] });
  });

  it('navigates home after successful login', async () => {
    store.login.mockResolvedValue({ state: 'AUTHENTICATED' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const component = TestBed.createComponent(Login).componentInstance as any;
    component.loginForm.identity().value.set('alice');
    component.loginForm.password().value.set('password');
    await component.login();
    expect(store.login).toHaveBeenCalledWith({ identity: 'alice', password: 'password' });
    expect(navigate).toHaveBeenCalledWith('/home');
  });

  it('offers eligible roles before finishing the session', async () => {
    store.login.mockResolvedValue({ state: 'ROLE_SELECTION_REQUIRED', eligibleRoles: [{ code: 'TENANT', displayName: 'Người thuê' }] });
    store.selectRole.mockResolvedValue({ state: 'AUTHENTICATED' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const component = TestBed.createComponent(Login).componentInstance as any;
    component.loginForm.identity().value.set('alice');
    component.loginForm.password().value.set('password');
    await component.login();
    expect(component.loginForm.password().value()).toBe('');
    expect(navigate).not.toHaveBeenCalled();
    component.selectedRole = component.roles()[0];
    await component.selectRole();
    expect(store.selectRole).toHaveBeenCalledWith({ roleCode: 'TENANT' });
    expect(navigate).toHaveBeenCalledWith('/home');
  });

  it('shows an error when credentials are rejected', async () => {
    store.login.mockRejectedValue(new Error('unauthorized'));
    const component = TestBed.createComponent(Login).componentInstance as any;
    component.loginForm.identity().value.set('alice');
    component.loginForm.password().value.set('password');
    await component.login();
    expect(component.error()).toBeTruthy();
  });
});
