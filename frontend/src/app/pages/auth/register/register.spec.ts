import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../../core/services/auth-service';
import { ClientCorrelationService } from '../../../core/services/client-correlation-service';
import { Register } from './register';

describe('Register', () => {
  let authService: { register: ReturnType<typeof vi.fn>; verifyEmail: ReturnType<typeof vi.fn>; loginWithGoogle: ReturnType<typeof vi.fn> };
  let correlation: { startAction: ReturnType<typeof vi.fn>; getClientActionId: ReturnType<typeof vi.fn>; completeAction: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    authService = { register: vi.fn(), verifyEmail: vi.fn(), loginWithGoogle: vi.fn() };
    correlation = { startAction: vi.fn().mockReturnValue('action'), getClientActionId: vi.fn().mockReturnValue('action'), completeAction: vi.fn() };
    TestBed.configureTestingModule({
      imports: [Register],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }, { provide: ClientCorrelationService, useValue: correlation }],
    });
  });

  it('initiates registration and completes correlation', async () => {
    authService.register.mockReturnValue(of({ state: 'REGISTRATION_PENDING' }));
    const component = TestBed.createComponent(Register).componentInstance as any;
    component.emailForm.email().value.set('test@example.com');
    await component.submitEmail();
    expect(authService.register).toHaveBeenCalledWith({ stage: 'INITIATE', email: 'test@example.com' });
    expect(component.stage()).toBe('sent');
    expect(correlation.completeAction).toHaveBeenCalledOnce();
  });

  it('shows an error and completes correlation when registration fails', async () => {
    authService.register.mockReturnValue(throwError(() => new Error('failed')));
    const component = TestBed.createComponent(Register).componentInstance as any;
    component.emailForm.email().value.set('test@example.com');
    await component.submitEmail();
    expect(component.stage()).toBe('email');
    expect(component.error()).toBeTruthy();
    expect(correlation.completeAction).toHaveBeenCalledOnce();
  });

  it('exchanges a verification token before completing registration', async () => {
    TestBed.overrideProvider(ActivatedRoute, { useValue: { snapshot: { queryParamMap: { get: () => 'verification-token' } } } });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    authService.verifyEmail.mockReturnValue(of({ completionToken: 'completion-token' }));
    authService.register.mockReturnValue(of({ state: 'REGISTRATION_COMPLETED' }));
    const component = TestBed.createComponent(Register).componentInstance as any;
    await component.ngOnInit();
    component.passwordForm.password().value.set('Password1234');
    component.passwordForm.confirmPassword().value.set('Password1234');
    await component.submitPassword();
    expect(authService.verifyEmail).toHaveBeenCalledWith({ token: 'verification-token' });
    expect(authService.register).toHaveBeenCalledWith({ stage: 'COMPLETE', token: 'completion-token', password: 'Password1234' });
    expect(component.stage()).toBe('complete');
  });

  it('rejects mismatched passwords without calling the API', async () => {
    const component = TestBed.createComponent(Register).componentInstance as any;
    component.passwordForm.password().value.set('Password1234');
    component.passwordForm.confirmPassword().value.set('Different123');
    await component.submitPassword();
    expect(authService.register).not.toHaveBeenCalled();
    expect(component.error()).toBeTruthy();
  });
});
