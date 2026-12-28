import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { TpSkeleton } from '@team-platform/ui';
import { filter } from 'rxjs';
import { MainSkeleton } from '../../components/main-skeleton/main-skeleton';
import { RoleCode } from '../../core/enums/uam';
import { SessionStore } from '../../core/stores/session-store';
import { Home } from '../home/home';
import { Footer } from './footer/footer';
import { NavBar } from './nav-bar/nav-bar';
import { SideBar } from './side-bar/side-bar';

@Component({
  selector: 'app-layout',
  imports: [NavBar, SideBar, Footer, RouterOutlet, MainSkeleton, TpSkeleton, Home],
  templateUrl: './layout.html',
  styleUrl: './layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Layout {
  private readonly sessionStore = inject(SessionStore);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  protected readonly latestSearch = signal('');
  protected readonly sideBarCollapsed = signal(false);
  protected readonly currentUrl = signal(this.router.url);
  protected readonly showAuth = computed(() =>
    this.currentUrl().split(/[?#]/, 1)[0].startsWith('/auth/'),
  );
  protected readonly showSideBar = computed(() => {
    const roleCode = this.sessionStore.currentUser()?.activeRoleCode;
    return (
      roleCode === RoleCode.SuperAdmin ||
      roleCode === RoleCode.Admin ||
      roleCode === RoleCode.Landlord
    );
  });
  protected readonly showInitialSkeleton = computed(() => {
    const path = this.currentUrl().split(/[?#]/, 1)[0];
    return (
      this.sessionStore.currentUser() === null &&
      path !== '/' &&
      path !== '/home' &&
      !path.startsWith('/auth/')
    );
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => this.currentUrl.set(event.urlAfterRedirects));
  }

  protected handleSearch(query: string): void {
    this.latestSearch.set(query);
  }

  protected toggleSideBar(): void {
    this.sideBarCollapsed.update((collapsed) => !collapsed);
  }

  protected expandSideBar(): void {
    this.sideBarCollapsed.set(false);
  }
}
