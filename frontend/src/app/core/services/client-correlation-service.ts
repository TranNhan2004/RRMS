import { Injectable } from '@angular/core';
import { createUUIDV7 } from '../utils/common';

export const CORRELATION_KEYS = {
  CLIENT_ACTION_ID: 'RRMS_CLIENT_ACTION_ID',
} as const;

@Injectable({
  providedIn: 'root',
})
export class ClientCorrelationService {
  getClientActionId(): string | null {
    return sessionStorage.getItem(CORRELATION_KEYS.CLIENT_ACTION_ID);
  }

  startAction(): string {
    const clientActionId = createUUIDV7();

    sessionStorage.setItem(CORRELATION_KEYS.CLIENT_ACTION_ID, clientActionId);

    return clientActionId;
  }

  getOrStartAction(): string {
    return this.getClientActionId() ?? this.startAction();
  }

  completeAction(): void {
    sessionStorage.removeItem(CORRELATION_KEYS.CLIENT_ACTION_ID);
  }

  createRequestId(): string {
    return createUUIDV7();
  }
}
