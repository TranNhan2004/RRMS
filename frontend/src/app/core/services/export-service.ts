import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ExportResponse } from '../models/export';
import { GetUsersRequest } from '../models/users';

@Injectable({
  providedIn: 'root',
})
export class ExportService {
  private readonly httpClient = inject(HttpClient);

  exportUsers(request: GetUsersRequest): Observable<ExportResponse> {
    return this.httpClient.post<ExportResponse>('export/users', request);
  }
}
