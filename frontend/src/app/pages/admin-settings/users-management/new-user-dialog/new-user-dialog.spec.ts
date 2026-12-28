import { TestBed } from '@angular/core/testing';
import { UserGender, UserGenderDisplay } from '../../../../core/enums/users';
import { RoleCode, RoleName } from '../../../../core/enums/uam';
import { NewUserDialog } from './new-user-dialog';

describe('NewUserDialog', () => {
  it('offers Super Admin with its Vietnamese display name', () => {
    TestBed.configureTestingModule({ imports: [NewUserDialog] })
      .overrideComponent(NewUserDialog, { set: { template: '', imports: [] } });
    const dialog = TestBed.createComponent(NewUserDialog).componentInstance;

    expect(dialog['roleOptions']).toContain(RoleCode.SuperAdmin);
    expect(dialog['displayRoleName'](RoleCode.SuperAdmin)).toBe(RoleName.SuperAdmin);
    expect(RoleName.SuperAdmin).toBe('Siêu quản trị viên');
  });
  it('uses localized gender labels while preserving gender values', () => {
    TestBed.configureTestingModule({ imports: [NewUserDialog] })
      .overrideComponent(NewUserDialog, { set: { template: '', imports: [] } });
    const dialog = TestBed.createComponent(NewUserDialog).componentInstance;
    expect(dialog['genderDisplay'].Male).toBe(UserGenderDisplay.Male);
    expect(dialog['genderDisplay'].Female).toBe(UserGenderDisplay.Female);
    dialog['onGenderChecked'](UserGender.Male, true);
    expect(dialog['selectedGender']()).toBe(UserGender.Male);
    dialog['onGenderChecked'](UserGender.Female, true);
    expect(dialog['selectedGender']()).toBe(UserGender.Female);
  });
});
