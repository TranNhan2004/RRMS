import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { skipAuthErrorHandling } from '../utils/auth';

@Injectable({ providedIn: 'root' })
export class CsrfService {
  private readonly httpClient = inject(HttpClient);

  getCsrf(): Observable<void> {
    return this.httpClient.get<void>('csrf', {
      context: skipAuthErrorHandling(),
    });
  }
}
