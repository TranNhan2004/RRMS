import { ChangeDetectionStrategy, Component, input, model, output } from '@angular/core';
import { TpConfirmationDialog } from '@team-platform/ui';
import type { UserListItem } from '../../../../core/models/users';

@Component({
  selector: 'app-disable-user-dialog',
  imports: [TpConfirmationDialog],
  templateUrl: './disable-user-dialog.html',
  styleUrl: './disable-user-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DisableUserDialog {
  readonly open = model(false);
  readonly user = input<UserListItem | null>(null);
  readonly completed = output<void>();

  protected confirmDisable(): void {
    if (!this.user()) return;
    this.completed.emit();
    this.open.set(false);
  }

  protected cancel(): void {
    this.open.set(false);
  }
}
