export const USERNAME_REGEX = /^[A-Za-z0-9]+$/;
export const EMAIL_REGEX =
  /^[A-Za-z0-9.!#$%&'*+\/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?)+$/;
export const PASSWORD_REGEX = /^[A-Za-z0-9!@#$%^&*()]{8,20}$/;
export const EMAIL_LOCAL_PART_REGEX = /^[A-Za-z0-9._%+-]+$/;
export const USERNAME_EMAIL_ALREADY_EXISTS_ERROR_MESSAGE =
  'the same username or email already exists';
