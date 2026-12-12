import { Component, input, output, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, RouterOutlet } from '@angular/router';
import { TpSkeleton } from '@team-platform/ui';
import { MainSkeleton } from '../../components/main-skeleton/main-skeleton';
import { RoleCode } from '../../core/enums/uam';
import { CurrentUser } from '../../core/models/users';
import { SessionStore } from '../../core/stores/session-store';
import { Layout } from './layout';
import { Footer } from './footer/footer';

@Component({ selector: 'app-nav-bar', template: '' })
class NavBarStub {
  readonly showSideBar = input(false);
  readonly sideBarCollapsed = input(false);
  readonly sideBarToggle = output<void>();
}

@Component({ selector: 'app-side-bar', template: '' })
class SideBarStub {
  readonly collapsed = input(false);
  readonly expandRequested = output<void>();
}

describe('Layout', () => {
  it('shows the sidebar and right-aligned footer only for management roles', async () => {
    const currentUser = signal<CurrentUser | null>(null);
    await TestBed.configureTestingModule({
      imports: [Layout],
      providers: [provideRouter([]), { provide: SessionStore, useValue: { currentUser } }],
    })
      .overrideComponent(Layout, {
        set: { imports: [NavBarStub, SideBarStub, Footer, RouterOutlet, MainSkeleton, TpSkeleton] },
      })
      .compileComponents();

    const fixture = TestBed.createComponent(Layout);
    const element: HTMLElement = fixture.nativeElement;
    for (const role of [RoleCode.Admin, RoleCode.Landlord, RoleCode.Tenant]) {
      currentUser.set({ activeRoleCode: role } as CurrentUser);
      fixture.detectChanges();
      const isManager = role !== RoleCode.Tenant;
      expect(!!element.querySelector('app-side-bar')).toBe(isManager);
      expect(element.querySelector('.rr-footer')?.classList.contains('rr-footer--right')).toBe(isManager);
      expect(element.textContent).toContain('Tìm và quản lý phòng trọ thông minh hơn');
      expect(element.querySelector('a[href="https://www.flaticon.com/authors/alihmirza111"]')).not.toBeNull();
    }
    currentUser.set(null);
    fixture.detectChanges();
    expect(element.querySelector('app-side-bar')).toBeNull();
    expect(element.querySelector('.rr-footer')?.classList.contains('rr-footer--right')).toBe(false);
  });
});
