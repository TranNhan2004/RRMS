import { TemplateRef } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { of } from 'rxjs';
import { DEFAULT_COLOR } from '../../../core/constants/common';
import { FilterOperator } from '../../../core/enums/common';
import {
  UserGender,
  UserGenderDisplay,
  UserStatus,
  UserStatusDisplay,
} from '../../../core/enums/users';
import { ClientCorrelationService } from '../../../core/services/client-correlation-service';
import { ToastService } from '../../../core/services/toast-service';
import { UserService } from '../../../core/services/user-service';
import { BirthDateFilterMenu } from './birth-date-filter-menu/birth-date-filter-menu';
import { UsersManagement } from './users-management';

describe('UsersManagement filter menus', () => {
  let fixture: ComponentFixture<UsersManagement>;
  let component: UsersManagement;
  const getUsers = vi.fn();
  const completeAction = vi.fn();

  beforeEach(async () => {
    getUsers.mockReset().mockReturnValue(
      of({
        items: [],
        totalItems: 0,
        currentPage: 1,
        itemsPerPage: 20,
        totalPages: 0,
        hasPreviousPage: false,
        hasNextPage: false,
      }),
    );
    completeAction.mockClear();
    await TestBed.configureTestingModule({
      imports: [UsersManagement],
      providers: [
        { provide: UserService, useValue: { getUsers } },
        { provide: ToastService, useValue: { enqueue: vi.fn() } },
        {
          provide: ClientCorrelationService,
          useValue: {
            startAction: vi.fn(() => 'filter-action'),
            getClientActionId: vi.fn(() => 'filter-action'),
            completeAction,
          },
        },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(UsersManagement);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await vi.waitFor(() => expect(getUsers).toHaveBeenCalledTimes(1));
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it.each([
    ['Vai trò', 'Lọc vai trò', 'role'],
    ['Giới tính', 'Lọc giới tính', 'sex'],
    ['Trạng thái', 'Lọc trạng thái', 'status'],
  ])('supports individual, partial and select-all states for %s', async (title, label, key) => {
    const trigger = fixture.nativeElement.querySelector(
      `[aria-label="Filter ${title}"]`,
    ) as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();
    const menu = document.querySelector(`[aria-label="${label}"]`) as HTMLElement;
    const checkboxes = menu.querySelectorAll<HTMLInputElement>('input[type="checkbox"]');
    const all = checkboxes[0];
    expect(menu.textContent).toContain('Chọn tất cả');
    expect(
      menu.querySelector('.rr-users-management__checkbox-filter-options')?.children.length,
    ).toBe(checkboxes.length - 1);
    checkboxes[1].click();
    fixture.detectChanges();
    expect(all.indeterminate).toBe(true);
    expect(all.checked).toBe(false);
    expect(component.tableConfig().columns.find((column) => column.key === key)?.hasFilter).toBe(
      true,
    );
    expect(
      (trigger.querySelector('.tp-table__filter-badge') as HTMLElement).style.backgroundColor,
    ).toBe(`var(--tp-color-${DEFAULT_COLOR}-500)`);
    all.click();
    fixture.detectChanges();
    expect(all.checked).toBe(true);
    expect(all.indeterminate).toBe(false);
    expect(menu.textContent).toContain('Bỏ chọn tất cả');
    expect(Array.from(checkboxes).every((checkbox) => checkbox.checked)).toBe(true);
    checkboxes[1].click();
    fixture.detectChanges();
    expect(all.indeterminate).toBe(true);
    all.click();
    fixture.detectChanges();
    all.click();
    fixture.detectChanges();
    expect(Array.from(checkboxes).every((checkbox) => !checkbox.checked)).toBe(true);
    expect(component.tableConfig().columns.find((column) => column.key === key)?.hasFilter).toBe(
      false,
    );
    // Selecting a menu option never closes the containing filter popover.
    expect(trigger.getAttribute('aria-expanded')).toBe('true');
  });

  it('shows the current text filter and removes the tooltip when cleared', () => {
    component.textFilters.set({ userName: 'Alice' });
    expect(
      component.tableConfig().columns.find((column) => column.key === 'userName')?.filterTooltip,
    ).toBe('Tên đăng nhập: "Alice"');
    component.textFilters.set({ userName: '  ' });
    expect(
      component.tableConfig().columns.find((column) => column.key === 'userName')?.filterTooltip,
    ).toBeUndefined();
  });

  it.each([
    [
      'status',
      'Trạng thái',
      'statusFilters',
      'statusOptions',
      [UserStatusDisplay.Active, UserStatusDisplay.Inactive, UserStatusDisplay.Pending],
    ],
    ['role', 'Vai trò', 'roleFilters', 'roleOptions', null],
    [
      'sex',
      'Giới tính',
      'genderFilters',
      'genderOptions',
      [UserGenderDisplay.Male, UserGenderDisplay.Female],
    ],
  ] as const)(
    'shows each selected %s option in a list including select all',
    (key, title, filter, options, labels) => {
      component[filter].set([...component[options]]);
      fixture.detectChanges();
      const column = component.tableConfig().columns.find((item) => item.key === key)!;
      expect(column.filterTooltipAriaDescription).toBe(
        `${title}: ${(labels ?? component[options]).join(', ')}`,
      );
      const view = (column.filterTooltip as TemplateRef<unknown>).createEmbeddedView({});
      view.detectChanges();
      const container = document.createElement('div');
      for (const node of view.rootNodes) {
        container.appendChild(node);
      }
      expect(
        Array.from(container.querySelectorAll('li'), (item) => item.textContent?.trim()),
      ).toEqual(labels ?? component[options]);
      view.destroy();
      component[filter].set([]);
      expect(
        component.tableConfig().columns.find((item) => item.key === key)?.filterTooltip,
      ).toBeUndefined();
    },
  );

  it.each([
    [
      { mode: 'exact', date: 9, month: null, year: 2000, displayValue: '' },
      'Ngày sinh: Ngày = 9, Năm = 2000',
    ],
    [
      {
        mode: 'range',
        fromDate: new Date(2001, 0, 2),
        toDate: new Date(2002, 10, 3),
        displayValue: '',
      },
      'Ngày sinh: Từ 02-01-2001 đến 03-11-2002',
    ],
    [
      { mode: 'range', fromDate: null, toDate: new Date(2002, 10, 3), displayValue: '' },
      'Ngày sinh: đến 03-11-2002',
    ],
    [{ mode: 'age', fromAge: 18, toAge: 30, displayValue: '' }, 'Ngày sinh: Từ 18 đến 30 tuổi'],
    [{ mode: 'age', fromAge: 18, toAge: null, displayValue: '' }, 'Ngày sinh: Từ 18 tuổi'],
  ] as const)('formats birth date filter tooltip', (filter, expected) => {
    component.birthDateFilter.set(filter);
    expect(
      component.tableConfig().columns.find((column) => column.key === 'birthDate')?.filterTooltip,
    ).toBe(expected);
    component.birthDateFilter.set(null);
    expect(
      component.tableConfig().columns.find((column) => column.key === 'birthDate')?.filterTooltip,
    ).toBeUndefined();
  });

  it('displays localized status and gender while keeping enum values', () => {
    expect(component.getStatus({ status: UserStatus.Active } as never).displayValue).toBe(
      UserStatusDisplay.Active,
    );
    expect(component.getStatus({ status: UserStatus.Inactive } as never).displayValue).toBe(
      UserStatusDisplay.Inactive,
    );
    expect(component.getStatus({ status: UserStatus.Pending } as never).displayValue).toBe(
      UserStatusDisplay.Pending,
    );
    expect(component.getSex({ sex: UserGender.Male } as never).displayValue).toBe(
      UserGenderDisplay.Male,
    );
    expect(component.getSex({ sex: UserGender.Female } as never).displayValue).toBe(
      UserGenderDisplay.Female,
    );
    component.onStatusFilterChange(true, UserStatus.Active);
    component.onGenderFilterChange(true, UserGender.Male);
    expect(component.statusFilters()).toEqual([UserStatus.Active]);
    expect(component.genderFilters()).toEqual([UserGender.Male]);
  });

  it('clears all column filters and reloads the first page without clearing global search', async () => {
    component.currentPage.set(3);
    component.globalSearch.set('search');
    component.textFilters.set({ userName: 'Alice' });
    component.statusFilters.set([...component.statusOptions]);
    component.roleFilters.set([...component.roleOptions]);
    component.genderFilters.set([...component.genderOptions]);
    component.birthDateFilter.set({
      mode: 'exact',
      date: 1,
      month: null,
      year: null,
      displayValue: '',
    });
    fixture.detectChanges();
    const button = fixture.nativeElement.querySelector(
      '.tp-table__clear-filters',
    ) as HTMLButtonElement;
    expect(button.disabled).toBe(false);
    button.click();
    fixture.detectChanges();
    expect(component.currentPage()).toBe(1);
    expect(component.globalSearch()).toBe('search');
    expect(component.textFilters()).toEqual({});
    expect(component.statusFilters()).toEqual([]);
    expect(component.roleFilters()).toEqual([]);
    expect(component.genderFilters()).toEqual([]);
    expect(component.birthDateFilter()).toBeNull();
    expect(button.disabled).toBe(true);
    await vi.waitFor(() => expect(getUsers).toHaveBeenCalledTimes(2), { timeout: 1500 });
    expect(getUsers.mock.calls[1][0].filterCriteria).toEqual([]);
  });

  it('debounces selections into the existing API filters and completes the correlation action', async () => {
    component.currentPage.set(3);
    component.onStatusFilterChange(true, component.statusOptions[0]);
    component.onGenderFilterChange(true);
    component.onRoleFilterChange(true, component.roleOptions[0]);
    expect(getUsers).toHaveBeenCalledTimes(1);
    await vi.waitFor(() => expect(getUsers).toHaveBeenCalledTimes(2), { timeout: 1500 });
    const request = getUsers.mock.calls[1][0];
    expect(request.currentPage).toBe(1);
    expect(request.filterCriteria).toEqual(
      expect.arrayContaining([
        {
          fieldName: 'status',
          operator: FilterOperator.Equals,
          values: [component.statusOptions[0]],
        },
        { fieldName: 'sex', operator: FilterOperator.Equals, values: component.genderOptions },
        {
          fieldName: 'role.displayName',
          operator: FilterOperator.Equals,
          values: [component.roleOptions[0]],
        },
      ]),
    );
    expect(completeAction).toHaveBeenCalledTimes(2);
  });

  it('opens the birthdate form directly, closes after apply and resets unsaved drafts on reopen', async () => {
    const trigger = fixture.nativeElement.querySelector(
      '[aria-label="Filter Ngày sinh"]',
    ) as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(document.querySelector('tp-input-filter')).toBeNull();
    expect(
      (document.querySelector('.tp-table__filter-menu-content') as HTMLElement).style.width,
    ).toBe('360px');
    const menu = fixture.debugElement.query(By.directive(BirthDateFilterMenu))
      .componentInstance as BirthDateFilterMenu;
    menu.apply.emit({ mode: 'exact', date: 12, month: null, year: null, displayValue: 'D = 12' });
    fixture.detectChanges();
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    expect(
      component.tableConfig().columns.find((column) => column.key === 'birthDate')?.hasFilter,
    ).toBe(true);
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();
    const day = document.querySelector(
      '.rr-birth-date-filter-menu__exact-fields input',
    ) as HTMLInputElement;
    expect(day.value).toBe('12');
    day.value = '20';
    day.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    trigger.click();
    fixture.detectChanges();
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(
      (document.querySelector('.rr-birth-date-filter-menu__exact-fields input') as HTMLInputElement)
        .value,
    ).toBe('12');
    menu.clear.emit();
    fixture.detectChanges();
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    expect(component.birthDateFilter()).toBeNull();
  });

  it('removes the server sort when the table returns to its neutral state', async () => {
    component.onSortChange(null);
    await vi.waitFor(() => expect(getUsers).toHaveBeenCalledTimes(2));
    expect(getUsers.mock.calls[1][0].sortFields).toEqual([]);
    expect(component.tableConfig().sort?.value).toBeNull();
  });
});
