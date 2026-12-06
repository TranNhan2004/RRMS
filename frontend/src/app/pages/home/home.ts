import { JsonPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
} from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/services/auth-service';
import { ClientCorrelationService } from '../../core/services/client-correlation-service';
import { SessionStore } from '../../core/stores/session-store';

@Component({
  selector: 'app-home',
  imports: [JsonPipe],
  templateUrl: './home.html',
  styleUrl: './home.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home implements OnInit {
  private readonly sessionStore = inject(SessionStore);
  private readonly correlation = inject(ClientCorrelationService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  readonly currentUser = computed(() => this.sessionStore.currentUser());

  ngOnInit(): void {
    const googleLogin = sessionStorage.getItem('RRMS_GOOGLE_LOGIN') === '1';
    sessionStorage.removeItem('RRMS_GOOGLE_LOGIN');
    const actionId = googleLogin ? this.correlation.getOrStartAction() : this.correlation.startAction();
    void this.sessionStore.load().then(async (authenticated) => {
      if (googleLogin && !authenticated) {
        const pending = await firstValueFrom(this.authService.getPendingSession());
        if (pending.state === 'ROLE_SELECTION_REQUIRED' && pending.eligibleRoles?.length) {
          await this.router.navigateByUrl('/auth/login', { state: { googleRoles: pending.eligibleRoles } });
        }
      }
    }).catch(() => {
      // Keep the home page available when the session cannot be loaded.
    }).finally(() => {
      if (this.correlation.getClientActionId() === actionId) {
        this.correlation.completeAction();
      }
    });
  }
}
