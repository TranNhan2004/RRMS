import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import type {
  CurrentUser,
  GetUsersRequest,
  GetUsersResponse,
  SetUserNameRequest,
  SetUserNameResponse,
} from '../models/users';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly httpClient = inject(HttpClient);

  getUsers(request: GetUsersRequest): Observable<GetUsersResponse> {
    return this.httpClient.post<GetUsersResponse>('users/all', request);
  }

  getCurrentUser(): Observable<CurrentUser> {
    return this.httpClient.get<CurrentUser>('users/me');
  }

  setUserName(request: SetUserNameRequest): Observable<SetUserNameResponse> {
    return this.httpClient.put<SetUserNameResponse>('users/me/user-name', request);
  }
}
