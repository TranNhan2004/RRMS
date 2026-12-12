import { CdkOverlayOrigin } from '@angular/cdk/overlay';
import { ChangeDetectionStrategy, Component, computed, inject, input, model } from '@angular/core';
import { Router } from '@angular/router';
import { TpDivider, TpPopoverMenu, TpTextButton } from '@team-platform/ui';
import { AuthStore } from '../../../../core/stores/auth-store';
import { SessionStore } from '../../../../core/stores/session-store';

@Component({
  selector: 'app-user-account-menu',
  imports: [TpPopoverMenu, TpDivider, TpTextButton],
  templateUrl: './user-account-menu.html',
  styleUrl: './user-account-menu.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserAccountMenu {
  private readonly authStore = inject(AuthStore);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  readonly open = model(false);
  readonly origin = input<CdkOverlayOrigin | null>(null);
  readonly currentUser = computed(() => this.sessionStore.currentUser());

  protected navigateTo(path: string): void {
    this.open.set(false);
    this.router.navigateByUrl(path);
  }

  async logout(): Promise<void> {
    this.open.set(false);
    await this.authStore.logout();
    await this.router.navigateByUrl('/auth/login');
  }
}
