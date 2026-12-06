import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import type { CurrentUser, SetUserNameRequest, SetUserNameResponse } from '../models/users';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly httpClient = inject(HttpClient);

  getCurrentUser(): Observable<CurrentUser> {
    return this.httpClient.get<CurrentUser>('users/me');
  }

  setUserName(request: SetUserNameRequest): Observable<SetUserNameResponse> {
    return this.httpClient.put<SetUserNameResponse>('users/me/user-name', request);
  }
}
