import { provideHttpClient } from '@angular/common/http';
import { CdkOverlayOrigin } from '@angular/cdk/overlay';
import { NO_ERRORS_SCHEMA, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SessionStore } from '../../../core/stores/session-store';
import { NavBar } from './nav-bar';

describe('NavBar authentication actions', () => {
  const status = signal<'unknown' | 'anonymous' | 'authenticated'>('anonymous');
  const currentUser = signal(null);

  beforeEach(() => {
    status.set('anonymous');
    TestBed.configureTestingModule({
      imports: [NavBar],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        { provide: SessionStore, useValue: { status, currentUser, isAuthenticated: () => status() === 'authenticated' } },
      ],
    }).overrideComponent(NavBar, { set: { imports: [CdkOverlayOrigin], schemas: [NO_ERRORS_SCHEMA] } });
    vi.spyOn(NavBar.prototype, 'ngOnInit').mockImplementation(() => {});
  });

  afterEach(() => vi.restoreAllMocks());

  it('shows guest actions that navigate to login and registration', () => {
    const fixture = TestBed.createComponent(NavBar);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture.detectChanges();
    const buttons = fixture.nativeElement.querySelectorAll('tp-button') as NodeListOf<HTMLElement>;
    expect(buttons.length).toBe(2);
    expect(buttons[0].textContent).toContain('Đăng nhập');
    expect(buttons[1].textContent).toContain('Đăng ký');
    buttons[0].dispatchEvent(new Event('onClick'));
    buttons[1].dispatchEvent(new Event('onClick'));
    expect(navigate).toHaveBeenNthCalledWith(1, '/auth/login');
    expect(navigate).toHaveBeenNthCalledWith(2, '/auth/register');
    expect(fixture.nativeElement.querySelector('tp-avatar')).toBeNull();
    expect(fixture.nativeElement.querySelector('tp-bell-notification')).toBeNull();
  });

  it('shows account actions for an authenticated user', () => {
    status.set('authenticated');
    const fixture = TestBed.createComponent(NavBar);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('tp-avatar')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('tp-bell-notification')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('tp-button')).toBeNull();
  });

  it('does not show guest actions while the session is loading', () => {
    status.set('unknown');
    const fixture = TestBed.createComponent(NavBar);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('tp-button')).toBeNull();
    expect(fixture.nativeElement.querySelector('tp-avatar')).toBeNull();
  });
});
