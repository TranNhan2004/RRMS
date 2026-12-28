import { HttpErrorResponse } from '@angular/common/http';
import {
  DEFAULT_DUPLICATE_ERROR_MESSAGE,
  DEFAULT_ERROR_MESSAGE,
  DEFAULT_TOO_MANY_REQUESTS_ERROR_MESSAGE,
} from '../constants/common';
import { ErrorResponse } from '../models/common';

// Field check
export function isNotEmpty(value: unknown): boolean {
  if (typeof value === 'string') {
    return value.trim().length > 0;
  }

  return value !== null && value !== undefined;
}

// Generic mapping enums
export function mapEnums<
  E1 extends Record<string, string | number>,
  E2 extends Record<keyof E1, string | number>,
>(source: E1, target: E2): Record<E1[keyof E1], E2[keyof E1]> {
  const keys = Object.keys(source).filter((key) => Number.isNaN(Number(key))) as (keyof E1)[];

  return Object.fromEntries(keys.map((key) => [source[key], target[key]])) as Record<
    E1[keyof E1],
    E2[keyof E1]
  >;
}

// Error resolver
type ErrorMappingCallback = (httpError: HttpErrorResponse) => string | null;

function formatFieldName(field: unknown): string {
  if (typeof field !== 'string') return '';

  const words = field
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/([A-Z]+)([A-Z][a-z])/g, '$1 $2')
    .trim();

  return words ? words[0].toUpperCase() + words.slice(1) : words;
}

export function resolveErrorMessage(
  error: unknown,
  mappingCallback: ErrorMappingCallback | null = null,
): string {
  if (!(error instanceof HttpErrorResponse)) {
    return DEFAULT_ERROR_MESSAGE;
  }

  if (error.status === 429) {
    return DEFAULT_TOO_MANY_REQUESTS_ERROR_MESSAGE;
  }

  if (error.status === 409) {
    const response = error.error as ErrorResponse | null;
    if (response?.message === DEFAULT_DUPLICATE_ERROR_MESSAGE) {
      const field = formatFieldName(response.details?.['field']);
      return `${field} is duplicated with value "${response.details?.['value']}"`;
    }
  }

  if (error.status >= 500 || error.status === 0) {
    return DEFAULT_ERROR_MESSAGE;
  }

  if (mappingCallback != null) {
    const message = mappingCallback(error);

    if (message != null) {
      return message;
    }
  }

  if (error.status >= 400 && error.status < 500) {
    const response = error.error as Partial<ErrorResponse> | null;
    if (typeof response?.message === 'string' && response.message.trim()) {
      return response.message.trim();
    }
  }

  return DEFAULT_ERROR_MESSAGE;
}

// ID generator
export function createUUIDV7(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  let timestamp = Date.now();

  for (let index = 5; index >= 0; index--) {
    bytes[index] = timestamp % 256;
    timestamp = Math.floor(timestamp / 256);
  }

  bytes[6] = (bytes[6] & 0x0f) | 0x70;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;

  const hex = Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join('');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}

// Date time transformer
export function resolveTimeZoneId(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
}

export function formatDateOnly(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function todayDate(): Date {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate());
}

export function shiftDateByYears(date: Date, yearOffset: number): Date {
  const year = date.getFullYear() + yearOffset;
  const month = date.getMonth();
  const day = Math.min(date.getDate(), new Date(year, month + 1, 0).getDate());
  return new Date(year, month, day);
}
