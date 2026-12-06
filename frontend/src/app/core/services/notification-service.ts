import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import {
  HttpTransportType,
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
} from '@microsoft/signalr';
import { delay, Observable, Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CLIENT_ACTION_ID_HEADER,
  CLIENT_REQUEST_ID_HEADER,
  CSRF_COOKIE_NAME,
  CSRF_HEADER_NAME,
} from '../constants/interceptors';
import {
  GetAllNotificationsRequest,
  GetAllNotificationsResponse,
  GetLatestNotificationForUserResponse,
  MarkNotificationsRequest,
  MarkNotificationsResponse,
  NotificationItem
} from '../models/notifications';
import { getCookie } from '../utils/cookie';
import { ClientCorrelationService } from './client-correlation-service';

interface RealtimeNotificationPayload {
  id: string;
  title: string;
  content: string;
  data: unknown;
  createdAt: string;
  readAt: string | null;
}

@Injectable({
  providedIn: 'root',
})
export class NotificationService {
  private readonly httpClient = inject(HttpClient);
  private readonly clientCorrelationService = inject(ClientCorrelationService);

  private readonly bellNotificationSubject = new Subject<NotificationItem>();

  private hubConnection: HubConnection | null = null;
  private hubConnectionStart: Promise<void> | null = null;

  readonly bellNotifications$: Observable<NotificationItem> =
    this.bellNotificationSubject.asObservable();

  getLatestNotificationForUser(
    isUnreadOnly = false,
  ): Observable<GetLatestNotificationForUserResponse> {
    return this.httpClient
      .post<GetLatestNotificationForUserResponse>('notifications/latest', { isUnreadOnly })
      .pipe(delay(0));
  }

  getAllNotifications(
    request: GetAllNotificationsRequest,
  ): Observable<GetAllNotificationsResponse> {
    return this.httpClient.post<GetAllNotificationsResponse>('notifications/all', request);
  }

  markNotifications(request: MarkNotificationsRequest): Observable<MarkNotificationsResponse> {
    return this.httpClient.patch<MarkNotificationsResponse>('notifications/mark-as-read', request);
  }

  startHubConnection(): Promise<void> {
    const connection = this.getHubConnection();

    if (connection.state !== HubConnectionState.Disconnected) {
      return this.hubConnectionStart ?? Promise.resolve();
    }

    const startPromise = connection.start().finally(() => {
      if (this.hubConnectionStart === startPromise) {
        this.hubConnectionStart = null;
      }
    });

    this.hubConnectionStart = startPromise;
    return startPromise;
  }

  async stopHubConnection(): Promise<void> {
    if (this.hubConnection) {
      await this.hubConnection.stop();
    }
  }

  private getHubConnection(): HubConnection {
    if (!this.hubConnection) {
      const hubUrl = environment.hubUrl;
      const headers: Record<string, string> = {
        [CLIENT_ACTION_ID_HEADER]: this.clientCorrelationService.getOrStartAction(),
        [CLIENT_REQUEST_ID_HEADER]: this.clientCorrelationService.createRequestId(),
      };
      const csrfToken = getCookie(CSRF_COOKIE_NAME);

      if (csrfToken) {
        headers[CSRF_HEADER_NAME] = csrfToken;
      }

      this.hubConnection = new HubConnectionBuilder()
        .withUrl(hubUrl, {
          headers,
          withCredentials: true,
          skipNegotiation: true,
          transport: HttpTransportType.WebSockets,
        })
        .withAutomaticReconnect()
        .build();

      this.hubConnection.on('NotificationCreated', (notification: RealtimeNotificationPayload) => {
        this.bellNotificationSubject.next({
          notificationId: notification.id,
          title: notification.title,
          content: notification.content,
          data: notification.data,
          sentAt: notification.createdAt,
          readAt: notification.readAt,
        });
      });
    }

    return this.hubConnection;
  }
}
