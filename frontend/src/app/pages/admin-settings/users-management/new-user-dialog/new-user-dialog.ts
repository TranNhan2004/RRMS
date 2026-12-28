import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  model,
  output,
  signal,
  untracked,
} from '@angular/core';
import { FormField, form, pattern, required } from '@angular/forms/signals';
import {
  TpButton,
  TpInput,
  TpInputDatePicker,
  TpInputSingleselect,
  TpRadio,
  type TpSelectOption,
  type TpSelectOptionDisplayFn,
} from '@team-platform/ui';
import { TitleDialog } from '../../../../components/title-dialog/title-dialog';
import { EMAIL_REGEX, USERNAME_REGEX } from '../../../../core/constants/users';
import { DEFAULT_COLOR } from '../../../../core/constants/common';
import { RoleCode, RoleName } from '../../../../core/enums/uam';
import { UserGender, UserGenderDisplay } from '../../../../core/enums/users';

export interface NewUserFormValue {
  userName: string;
  email: string;
  firstName: string;
  lastName: string;
  role: TpSelectOption | null;
  sex: UserGender | null;
  birthDate: Date | null;
}

@Component({
  selector: 'app-new-user-dialog',
  imports: [
    TitleDialog,
    TpButton,
    TpInput,
    TpInputDatePicker,
    TpInputSingleselect,
    TpRadio,
    FormField,
  ],
  templateUrl: './new-user-dialog.html',
  styleUrl: './new-user-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewUserDialog {
  protected readonly DEFAULT_COLOR = DEFAULT_COLOR;
  readonly open = model(false);
  readonly created = output<NewUserFormValue>();
  protected readonly roleOptions = [RoleCode.SuperAdmin, RoleCode.Admin, RoleCode.Landlord, RoleCode.Tenant];
  protected readonly genders = UserGender;
  protected readonly genderDisplay = UserGenderDisplay;
  private readonly formModel = signal<NewUserFormValue>({
    userName: '',
    email: '',
    firstName: '',
    lastName: '',
    role: null,
    sex: null,
    birthDate: null,
  });
  protected readonly selectedGender = computed(() => this.formModel().sex);
  protected readonly userForm = form(this.formModel, (user) => {
    required(user.userName, { message: 'Username is required.' });
    pattern(user.userName, USERNAME_REGEX, {
      message: 'Username can only contain letters and numbers.',
    });
    required(user.email, { message: 'Email is required.' });
    pattern(user.email, EMAIL_REGEX, { message: 'Enter a valid email address.' });
    required(user.role, { message: 'Role is required.' });
  });
  protected readonly displayRoleName: TpSelectOptionDisplayFn = (option) => {
    switch (option) {
      case RoleCode.SuperAdmin:
        return RoleName.SuperAdmin;
      case RoleCode.Admin:
        return RoleName.Admin;
      case RoleCode.Landlord:
        return RoleName.Landlord;
      case RoleCode.Tenant:
        return RoleName.Tenant;
      default:
        return '';
    }
  };

  constructor() {
    effect(() => {
      if (this.open()) {
        untracked(() => this.resetForm());
      }
    });
  }

  protected createUser(): void {
    this.trimFormValues();
    if (!this.userForm().valid()) {
      this.markFormTouched();
      return;
    }
    this.created.emit({ ...this.formModel() });
    this.open.set(false);
  }

  protected cancel(): void {
    this.open.set(false);
  }

  private trimFormValues(): void {
    this.formModel.update((values) => ({
      ...values,
      userName: values.userName.trim(),
      email: values.email.trim(),
      firstName: values.firstName.trim(),
      lastName: values.lastName.trim(),
    }));
  }

  private markFormTouched(): void {
    this.userForm.userName().markAsTouched();
    this.userForm.email().markAsTouched();
    this.userForm.role().markAsTouched();
  }

  protected onGenderChecked(gender: UserGender, checked: boolean): void {
    if (checked) {
      this.formModel.update((values) => ({ ...values, sex: gender }));
    }
  }

  private resetForm(): void {
    this.userForm().reset({
      userName: '',
      email: '',
      firstName: '',
      lastName: '',
      role: null,
      sex: null,
      birthDate: null,
    });
  }
}
