import { JsonPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
} from '@angular/core';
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
  readonly currentUser = computed(() => this.sessionStore.currentUser());

  ngOnInit(): void {
    const actionId = this.correlation.startAction();
    void this.sessionStore.load().catch(() => {
      // Keep the home page available when the session cannot be loaded.
    }).finally(() => {
      if (this.correlation.getClientActionId() === actionId) {
        this.correlation.completeAction();
      }
    });
  }
}
