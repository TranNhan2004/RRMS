import type { FilterRequest } from './common';

export interface CurrentUser {
  id: string;
  userName: string | null;
  email: string;
  activeRoleCode: string;
  activeRoleName: string;
  profile: CurrentUserProfile | null;
}

export interface CurrentUserProfile {
  nationalIdNumber: string | null;
  firstName: string | null;
  lastName: string | null;
  birthDate: string | null;
  sex: string | null;
  addressUpdatedAt: string | null;
  addressLine: CurrentUserProfileAddressLine | null;
}

export interface CurrentUserProfileAddressLine {
  addressLineId: string;
  addressLineDetails: string;
  wardId: string;
  wardName: string;
  provinceId: string;
  provinceName: string;
}

export interface SetUserNameRequest {
  userName: string;
}

export interface SetUserNameResponse {
  userName: string;
}

export type GetUsersRequest = FilterRequest;
