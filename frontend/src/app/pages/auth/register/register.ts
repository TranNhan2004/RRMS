import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { form, FormField, maxLength, minLength, pattern, required } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TpButton, TpCheckbox, TpInput } from '@team-platform/ui';
import { firstValueFrom } from 'rxjs';
import { DEFAULT_COLOR } from '../../../core/constants/common';
import { EMAIL_REGEX, PASSWORD_REGEX } from '../../../core/constants/users';
import { AuthService } from '../../../core/services/auth-service';
import { ClientCorrelationService } from '../../../core/services/client-correlation-service';

@Component({
  selector: 'app-register',
  imports: [FormsModule, FormField, RouterLink, TpButton, TpCheckbox, TpInput],
  templateUrl: './register.html',
  styleUrl: './register.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register implements OnInit {
  protected readonly DEFAULT_COLOR = DEFAULT_COLOR;
  protected readonly authService = inject(AuthService);
  private readonly correlation = inject(ClientCorrelationService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly stage = signal<'email' | 'sent' | 'verifying' | 'password' | 'complete'>(
    'email',
  );
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly passwordVisible = signal(false);
  private readonly emailModel = signal({ email: '' });
  protected readonly emailForm = form(this.emailModel, (fields) => {
    required(fields.email, { message: 'Trường này là bắt buộc' });
    pattern(fields.email, EMAIL_REGEX, { message: 'Email không hợp lệ' });
    maxLength(fields.email, 255, { message: 'Email quá dài' });
  });
  private readonly passwordModel = signal({ password: '', confirmPassword: '' });
  protected readonly passwordForm = form(this.passwordModel, (fields) => {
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
    required(fields.confirmPassword, { message: 'Trường này là bắt buộc' });
    maxLength(fields.confirmPassword, 20, { message: 'Mật khẩu quá dài' });
  });
  private completionToken = '';

  async ngOnInit(): Promise<void> {
    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      return;
    }
    this.stage.set('verifying');
    void this.router.navigate([], { relativeTo: this.route, queryParams: {}, replaceUrl: true });
    const actionId = this.correlation.startAction();
    try {
      const response = await firstValueFrom(this.authService.verifyEmail({ token }));
      if (!response.completionToken) {
        throw new Error('Missing completion token');
      }
      this.completionToken = response.completionToken;
      this.stage.set('password');
    } catch {
      this.stage.set('email');
      this.error.set('Liên kết xác minh không hợp lệ hoặc đã hết hạn. Vui lòng đăng ký lại.');
    } finally {
      if (this.correlation.getClientActionId() === actionId) {
        this.correlation.completeAction();
      }
    }
  }

  protected async submitEmail(): Promise<void> {
    if (this.busy()) return;
    if (!this.emailForm().valid()) {
      this.emailForm.email().markAsTouched();
      return;
    }
    this.busy.set(true);
    this.error.set('');
    const actionId = this.correlation.startAction();
    try {
      await firstValueFrom(
        this.authService.register({ stage: 'INITIATE', email: this.emailModel().email.trim() }),
      );
      this.stage.set('sent');
    } catch {
      this.error.set('Không thể gửi yêu cầu. Vui lòng thử lại sau.');
    } finally {
      if (this.correlation.getClientActionId() === actionId) this.correlation.completeAction();
      this.busy.set(false);
    }
  }

  protected async submitPassword(): Promise<void> {
    if (this.busy()) return;
    if (!this.passwordForm().valid()) {
      this.passwordForm.password().markAsTouched();
      this.passwordForm.confirmPassword().markAsTouched();
      return;
    }
    if (this.passwordModel().password !== this.passwordModel().confirmPassword) {
      this.error.set('Mật khẩu nhập lại không khớp.');
      return;
    }
    this.busy.set(true);
    this.error.set('');
    const actionId = this.correlation.startAction();
    try {
      await firstValueFrom(
        this.authService.register({
          stage: 'COMPLETE',
          token: this.completionToken,
          password: this.passwordModel().password,
        }),
      );
      this.completionToken = '';
      this.passwordForm().reset({ password: '', confirmPassword: '' });
      this.stage.set('complete');
    } catch {
      this.error.set(
        'Không thể hoàn tất đăng ký. Liên kết có thể đã hết hạn; vui lòng đăng ký lại.',
      );
    } finally {
      if (this.correlation.getClientActionId() === actionId) this.correlation.completeAction();
      this.busy.set(false);
    }
  }
}
