import { JsonPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../core/services/auth-service';
import { ClientCorrelationService } from '../../core/services/client-correlation-service';

@Component({
  selector: 'app-home',
  imports: [JsonPipe],
  templateUrl: './home.html',
  styleUrl: './home.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly clientCorrelationService = inject(ClientCorrelationService);
  private readonly destroyRef = inject(DestroyRef);
  readonly currentUser = computed(() => this.authService.currentUser());

  ngOnInit(): void {
    this.clientCorrelationService.startAction();
    this.authService.checkAuthentication().pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
    this.clientCorrelationService.completeAction();
  }
}
