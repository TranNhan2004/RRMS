import {
    ChangeDetectionStrategy,
    Component,
    computed,
    effect,
    input,
    model,
    output,
    signal,
    untracked,
} from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { TpButton, TpInputSingleselect, type TpSelectOption } from '@team-platform/ui';
import { TitleDialog } from '../../../../components/title-dialog/title-dialog';
import { DEFAULT_COLOR } from '../../../../core/constants/common';
import { RoleName } from '../../../../core/enums/uam';
import type { UserListItem } from '../../../../core/models/users';

@Component({
  selector: 'app-change-role-dialog',
  imports: [TitleDialog, TpButton, TpInputSingleselect, FormField],
  templateUrl: './change-role-dialog.html',
  styleUrl: './change-role-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangeRoleDialog {
  protected readonly DEFAULT_COLOR = DEFAULT_COLOR;
  readonly open = model(false);
  readonly user = input<UserListItem | null>(null);
  readonly completed = output<RoleName>();
  protected readonly roleOptions = [RoleName.SuperAdmin, RoleName.Admin, RoleName.Landlord, RoleName.Tenant];
  private readonly roleModel = signal<{ roleName: TpSelectOption | null }>({ roleName: null });
  protected readonly roleForm = form(this.roleModel, (role) => {
    required(role.roleName, { message: 'Role is required.' });
  });
  protected readonly selectedRoleIsCurrent = computed(() => {
    const selectedRole = this.roleModel().roleName;
    return (
      selectedRole !== null &&
      (this.user()?.roles.some((role) => role.displayName === selectedRole) ?? false)
    );
  });

  constructor() {
    effect(() => {
      if (this.open()) {
        untracked(() => this.roleForm().reset({ roleName: null }));
      }
    });
  }

  protected confirmChangeRole(): void {
    this.roleForm.roleName().markAsTouched();
    const roleName = this.roleModel().roleName;
    if (
      !this.user() ||
      !this.roleForm().valid() ||
      this.selectedRoleIsCurrent() ||
      !this.roleOptions.includes(roleName as RoleName)
    )
      return;
    this.completed.emit(roleName as RoleName);
    this.open.set(false);
  }

  protected cancel(): void {
    this.open.set(false);
  }
}
