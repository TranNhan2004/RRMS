import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField, form, maxLength, minLength, pattern, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import {
  TpButton,
  TpCheckbox,
  TpInput,
  TpInputSingleselect,
  TpSelectOption,
} from '@team-platform/ui';
import { DEFAULT_COLOR } from '../../../core/constants/common';
import { EMAIL_REGEX, PASSWORD_REGEX, USERNAME_REGEX } from '../../../core/constants/users';
import { EligibleRole } from '../../../core/models/auth';
import { AuthService } from '../../../core/services/auth-service';
import { AuthStore } from '../../../core/stores/auth-store';

@Component({
  selector: 'app-login',
  imports: [FormsModule, FormField, RouterLink, TpButton, TpCheckbox, TpInput, TpInputSingleselect],
  templateUrl: './login.html',
  styleUrl: './login.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  protected readonly DEFAULT_COLOR = DEFAULT_COLOR;
  protected readonly authStore = inject(AuthStore);
  protected readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly error = signal('');
  protected readonly passwordVisible = signal(false);
  protected readonly roles = signal<EligibleRole[]>(history.state?.googleRoles ?? []);
  private readonly formModel = signal({ identity: '', password: '' });
  protected readonly loginForm = form(this.formModel, (fields) => {
    required(fields.identity, { message: 'Trường này là bắt buộc' });
    maxLength(fields.identity, 255, { message: 'Email hoặc tên đăng nhập quá dài' });
    pattern(
      fields.identity,
      ({ value }) => (value()?.includes('@') ? EMAIL_REGEX : USERNAME_REGEX),
      {
        message: 'Email hoặc tên đăng nhập không hợp lệ',
      },
    );
    required(fields.password, { message: 'Trường này là bắt buộc' });
    minLength(fields.password, 8, {
      message: 'Mật khẩu phải có 8–20 ký tự gồm chữ, số hoặc !@#$%^&*()',
    });
    maxLength(fields.password, 20, {
      message: 'Mật khẩu phải có 8–20 ký tự gồm chữ, số hoặc !@#$%^&*()',
    });
    pattern(fields.password, PASSWORD_REGEX, {
      message: 'Mật khẩu phải có 8–20 ký tự gồm chữ, số hoặc !@#$%^&*()',
    });
  });
  protected selectedRole: TpSelectOption | null = null;
  protected readonly roleLabel = (option: TpSelectOption): string =>
    (option as EligibleRole).displayName;

  protected async login(): Promise<void> {
    if (!this.loginForm().valid()) {
      this.loginForm.identity().markAsTouched();
      this.loginForm.password().markAsTouched();
      return;
    }
    this.error.set('');
    try {
      const result = await this.authStore.login({
        identity: this.formModel().identity.trim(),
        password: this.formModel().password,
      });
      if (result.state === 'ROLE_SELECTION_REQUIRED') {
        this.roles.set(result.eligibleRoles ?? []);
        this.loginForm.password().value.set('');
      } else {
        await this.router.navigateByUrl('/home');
      }
    } catch {
      this.error.set('Không thể đăng nhập. Vui lòng kiểm tra thông tin và thử lại.');
    }
  }

  protected async selectRole(): Promise<void> {
    this.error.set('');
    try {
      await this.authStore.selectRole({ roleCode: (this.selectedRole as EligibleRole).code });
      await this.router.navigateByUrl('/home');
    } catch {
      this.error.set('Không thể chọn vai trò. Vui lòng thử lại hoặc đăng nhập lại.');
    }
  }
}
