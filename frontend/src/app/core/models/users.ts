import type { FilterRequest, FilterResult } from './common';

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

export interface UserListItem {
  userName: string | null;
  email: string;
  firstName: string | null;
  lastName: string | null;
  status: string;
  roles: UserListRole[];
  sex: string | null;
  birthDate: string | null;
}

export interface UserListRole {
  code: string;
  displayName: string;
}

export type GetUsersResponse = FilterResult<UserListItem>;
