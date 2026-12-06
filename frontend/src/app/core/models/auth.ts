import { CurrentUser } from './users';

export interface LoginRequest {
  identity: string;
  password: string;
}

export interface LoginResponse {
  state: LoginState;
  userId: string | null;
  userName: string | null;
  activeRole: string | null;
  pendingExpiresAt: string | null;
  eligibleRoles: EligibleRole[] | null;
}

export interface EligibleRole {
  code: string;
  displayName: string;
}

export type RegistrationRequest =
  { stage: 'INITIATE'; email: string } | { stage: 'COMPLETE'; token: string; password: string };

export interface RegistrationResponse {
  state: string;
  completionToken: string | null;
}

export interface VerifyEmailRequest {
  token: string;
}

export interface VerifyEmailResponse {
  state: string;
  completionToken: string | null;
}

export interface SelectRoleRequest {
  roleCode: string;
}

export interface GoogleLinkResponse {
  authorizationUrl: string;
}

export interface SessionResponse {
  reference: string;
  activeRole: string | null;
  issuedAt: string | null;
  expiresAt: string | null;
}

export interface SessionState {
  user: CurrentUser | null;
  status: SessionStatus;
}

export type SessionStatus = 'unknown' | 'authenticated' | 'anonymous';
export type AuthOperation =
  'idle' | 'login' | 'select-role' | 'switch-role' | 'logout' | 'logout-all';

export type LoginState =
  | 'REGISTRATION_PENDING'
  | 'REGISTRATION_COMPLETED'
  | 'EMAIL_VERIFIED'
  | 'ROLE_SELECTION_REQUIRED'
  | 'AUTHENTICATED';
