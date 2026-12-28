import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  TemplateRef,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  TpCheckbox,
  TpChip,
  TpInput,
  TpInputValue,
  TpSearchBar,
  TpSelectOption,
  TpTable,
  TpTableCellContent,
  TpTableColumn,
  TpTableConfig,
  TpTableData,
  TpTableFilterContent,
  TpTablePageChange,
  TpTableSort,
} from '@team-platform/ui';
import { EMPTY, Subject, catchError, debounceTime, finalize, switchMap, tap, timer } from 'rxjs';
import { MainSkeleton } from '../../../components/main-skeleton/main-skeleton';
import {
  DEFAULT_CHIP_MAPPING,
  DEFAULT_TABLE_CHOOSE_PAGE_TITLE,
  DEFAULT_TABLE_EMPTY_MESSAGE,
  DEFAULT_TABLE_FIRST_TITLE,
  DEFAULT_TABLE_LAST_TITLE,
  DEFAULT_TABLE_NEXT_TITLE,
  DEFAULT_TABLE_PAGE_SIZE_TITLE,
  DEFAULT_TABLE_PREV_TITLE,
  DEFAULT_TABLE_RELOAD_TITLE,
  DEFAULT_TABLE_TOTAL_ROWS_TITLE,
} from '../../../core/constants/common';
import { FilterOperator, TemporalPartType } from '../../../core/enums/common';
import { RoleCode, RoleName } from '../../../core/enums/uam';
import {
  UserGender,
  UserGenderDisplay,
  UserStatus,
  UserStatusDisplay,
} from '../../../core/enums/users';
import { ChipMapping, FilterCriterionRequest } from '../../../core/models/common';
import { GetUsersRequest, UserListRole } from '../../../core/models/users';
import { ClientCorrelationService } from '../../../core/services/client-correlation-service';
import { ToastService } from '../../../core/services/toast-service';
import { UserService } from '../../../core/services/user-service';
import {
  formatDateOnly,
  isNotEmpty,
  mapEnums,
  resolveErrorMessage,
  resolveTimeZoneId,
  shiftDateByYears,
  todayDate,
} from '../../../core/utils/common';
import { DEFAULT_COLOR } from './../../../core/constants/common';
import { UserListItem } from './../../../core/models/users';
import {
  BirthDateFilterMenu,
  type BirthDateFilterValue,
} from './birth-date-filter-menu/birth-date-filter-menu';

type UserFilterField = 'firstName' | 'lastName' | 'userName' | 'email';

@Component({
  selector: 'app-users-management',
  imports: [
    TpChip,
    TpInput,
    TpCheckbox,
    TpSearchBar,
    TpTable,
    TpTableCellContent,
    TpTableFilterContent,
    DatePipe,
    BirthDateFilterMenu,
    MainSkeleton,
  ],
  templateUrl: './users-management.html',
  styleUrl: './users-management.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersManagement implements OnInit {
  private readonly userService = inject(UserService);
  private readonly clientCorrelationService = inject(ClientCorrelationService);
  private readonly toastService = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly filterChanges = new Subject<void>();
  private readonly userRequests = new Subject<GetUsersRequest>();

  protected readonly DEFAULT_COLOR = DEFAULT_COLOR;

  readonly users = signal<UserListItem[]>([]);
  readonly totalUsers = signal(0);
  readonly currentPage = signal(1);
  readonly pageSize = signal(20);
  readonly globalSearch = signal('');
  readonly textFilters = signal<Partial<Record<UserFilterField, string>>>({});
  readonly roleFilters = signal<string[]>([]);
  readonly statusFilters = signal<string[]>([]);
  readonly genderFilters = signal<string[]>([]);
  readonly birthDateFilter = signal<BirthDateFilterValue | null>(null);
  readonly loading = signal(true);
  readonly initialLoading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly statusDisplay = mapEnums(UserStatus, UserStatusDisplay);
  readonly genderDisplay = mapEnums(UserGender, UserGenderDisplay);
  readonly statusOptions = [UserStatus.Active, UserStatus.Inactive, UserStatus.Pending];
  readonly genderOptions = [UserGender.Male, UserGender.Female];
  readonly roleOptions = [RoleName.SuperAdmin, RoleName.Admin, RoleName.Landlord, RoleName.Tenant];
  getStatus(user: UserListItem): ChipMapping {
    const status = user.status.toLowerCase();
    if (status === UserStatus.Active.toLowerCase())
      return { color: 'emerald', displayValue: UserStatusDisplay.Active };
    if (status === UserStatus.Inactive.toLowerCase())
      return { color: 'red', displayValue: UserStatusDisplay.Inactive };
    if (status === UserStatus.Pending.toLowerCase())
      return { color: 'amber', displayValue: UserStatusDisplay.Pending };
    return DEFAULT_CHIP_MAPPING;
  }

  getRole(role: UserListRole): ChipMapping {
    const normalizedRoleCode = role.code.toLowerCase();
    if (normalizedRoleCode === RoleCode.SuperAdmin.toLowerCase())
      return { color: 'purple', displayValue: role.displayName };
    if (normalizedRoleCode === RoleCode.Admin.toLowerCase())
      return { color: 'blue', displayValue: role.displayName };
    if (normalizedRoleCode === RoleCode.Landlord.toLowerCase())
      return { color: 'amber', displayValue: role.displayName };
    if (normalizedRoleCode === RoleCode.Tenant.toLowerCase())
      return { color: 'emerald', displayValue: role.displayName };
    return DEFAULT_CHIP_MAPPING;
  }

  getSex(user: UserListItem): ChipMapping {
    const sex = user.sex?.toLowerCase();
    if (sex === UserGender.Male.toLowerCase())
      return { color: 'blue', displayValue: UserGenderDisplay.Male };
    if (sex === UserGender.Female.toLowerCase())
      return { color: 'amber', displayValue: UserGenderDisplay.Female };
    return DEFAULT_CHIP_MAPPING;
  }

  protected dateOnlyAsUtc(value: string): string {
    return `${value}T00:00:00Z`;
  }

  private readonly activeSort = signal<TpTableSort | null>({
    key: 'userName',
    direction: 'asc',
  });

  private readonly columns: readonly TpTableColumn<UserListItem>[] = [
    { key: 'userName', title: 'Tên đăng nhập', sortable: true, width: '210px' },
    { key: 'email', title: 'Email', sortable: true, width: '250px' },
    { key: 'lastName', title: 'Họ', sortable: true, width: '140px' },
    { key: 'firstName', title: 'Tên', sortable: true, width: '140px' },
    { key: 'status', title: 'Trạng thái', sortable: true, width: '180px' },
    { key: 'role', title: 'Vai trò', sortable: false, width: '420px' },
    {
      key: 'birthDate',
      title: 'Ngày sinh',
      sortable: true,
      width: '180px',
      filterMenuWidth: '360px',
    },
    { key: 'sex', title: 'Giới tính', sortable: true, width: '160px' },
  ];

  readonly tableData = computed<TpTableData<UserListItem>>(() => ({
    rows: this.users(),
    dataMode: 'server',
    totalRows: this.totalUsers(),
  }));

  readonly tableState = computed(() => ({ loading: { enabled: this.loading() } }));

  private readonly statusTooltip = viewChild<TemplateRef<unknown>>('statusTooltip');
  private readonly roleTooltip = viewChild<TemplateRef<unknown>>('roleTooltip');
  private readonly genderTooltip = viewChild<TemplateRef<unknown>>('genderTooltip');

  readonly tableConfig = computed<TpTableConfig<UserListItem>>(() => ({
    columns: this.columns.map((column) => {
      const birthDate = this.birthDateFilter();
      return {
        ...column,
        filterable: true,
        filterTooltip:
          column.key === 'status'
            ? this.statusFilters().length
              ? this.statusTooltip()
              : undefined
            : column.key === 'role'
              ? this.roleFilters().length
                ? this.roleTooltip()
                : undefined
              : column.key === 'sex'
                ? this.genderFilters().length
                  ? this.genderTooltip()
                  : undefined
                : column.key === 'birthDate'
                  ? birthDate?.mode === 'exact'
                    ? `${column.title}: ${[
                        birthDate.date !== null ? `Ngày = ${birthDate.date}` : '',
                        birthDate.month !== null ? `Tháng = ${birthDate.month}` : '',
                        birthDate.year !== null ? `Năm = ${birthDate.year}` : '',
                      ]
                        .filter(Boolean)
                        .join(', ')}`
                    : birthDate?.mode === 'range'
                      ? `${column.title}: ${[
                          birthDate.fromDate
                            ? `Từ ${formatDateOnly(birthDate.fromDate).split('-').reverse().join('-')}`
                            : '',
                          birthDate.toDate
                            ? `đến ${formatDateOnly(birthDate.toDate).split('-').reverse().join('-')}`
                            : '',
                        ]
                          .filter(Boolean)
                          .join(' ')}`
                      : birthDate?.mode === 'age'
                        ? `${column.title}: ${[
                            birthDate.fromAge !== null ? `Từ ${birthDate.fromAge}` : '',
                            birthDate.toAge !== null ? `đến ${birthDate.toAge}` : '',
                          ]
                            .filter(Boolean)
                            .join(' ')} tuổi`
                        : undefined
                  : this.textFilterValue(column.key).trim()
                    ? `${column.title}: "${this.textFilterValue(column.key)}"`
                    : undefined,
        filterTooltipAriaDescription:
          column.key === 'status' && this.statusFilters().length
            ? `${column.title}: ${[this.statusFilters().includes(UserStatus.Active) ? UserStatusDisplay.Active : '', this.statusFilters().includes(UserStatus.Inactive) ? UserStatusDisplay.Inactive : '', this.statusFilters().includes(UserStatus.Pending) ? UserStatusDisplay.Pending : ''].filter(Boolean).join(', ')}`
            : column.key === 'role' && this.roleFilters().length
              ? `${column.title}: ${this.roleFilters().join(', ')}`
              : column.key === 'sex' && this.genderFilters().length
                ? `${column.title}: ${[this.genderFilters().includes(UserGender.Male) ? UserGenderDisplay.Male : '', this.genderFilters().includes(UserGender.Female) ? UserGenderDisplay.Female : ''].filter(Boolean).join(', ')}`
                : undefined,
        filterMenuWidth:
          column.filterMenuWidth ??
          (column.key === 'role' || column.key === 'status' ? '360px' : '240px'),
        hasFilter:
          column.key === 'role'
            ? this.roleFilters().length > 0
            : column.key === 'status'
              ? this.statusFilters().length > 0
              : column.key === 'sex'
                ? this.genderFilters().length > 0
                : column.key === 'birthDate'
                  ? this.birthDateFilter() !== null
                  : !!this.textFilterValue(column.key).trim(),
      };
    }),
    maxCellContentLength: 64,
    maxHeight: '65vh',
    rowHeight: '40px',
    loadingColor: DEFAULT_COLOR,
    emptyMessage: DEFAULT_TABLE_EMPTY_MESSAGE,
    filter: {
      enabled: true,
      hasFilteredColor: `var(--tp-color-${DEFAULT_COLOR}-500)`,
    },
    sort: { enabled: true, value: this.activeSort() },
    pagination: {
      enabled: true,
      page: this.currentPage(),
      pageSize: this.pageSize(),
      pageSizeOptions: [10, 20, 50, 100],
      prevPageButtonDisabled: this.loading(),
      nextPageButtonDisabled: this.loading(),
      pageSizeTitle: DEFAULT_TABLE_PAGE_SIZE_TITLE,
      totalRowsTitle: DEFAULT_TABLE_TOTAL_ROWS_TITLE,
      firstPageTitle: DEFAULT_TABLE_FIRST_TITLE,
      prevPageTitle: DEFAULT_TABLE_PREV_TITLE,
      choosePageTitle: DEFAULT_TABLE_CHOOSE_PAGE_TITLE,
      nextPageTitle: DEFAULT_TABLE_NEXT_TITLE,
      lastPageTitle: DEFAULT_TABLE_LAST_TITLE,
    },
    clearFilters: {
      enabled: true,
      title: 'Xóa bộ lọc',
      buttonDisabled:
        !this.textFilterValue('userName').trim() &&
        !this.textFilterValue('email').trim() &&
        !this.textFilterValue('firstName').trim() &&
        !this.textFilterValue('lastName').trim() &&
        this.statusFilters().length === 0 &&
        this.roleFilters().length === 0 &&
        this.genderFilters().length === 0 &&
        this.birthDateFilter() === null,
    },
    reload: {
      enabled: true,
      buttonDisabled: this.loading(),
      title: DEFAULT_TABLE_RELOAD_TITLE,
    },
    rowTrackBy: (row, _) => row.email,
  }));

  constructor() {
    this.filterChanges
      .pipe(debounceTime(500), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadUsers());

    this.userRequests
      .pipe(
        switchMap((request) => {
          this.loading.set(true);
          this.loadError.set(null);
          const actionId = this.clientCorrelationService.startAction();

          return timer(0).pipe(
            switchMap(() => this.userService.getUsers(request)),
            tap((result) => {
              this.users.set(result.items);
              this.totalUsers.set(result.totalItems);
              this.initialLoading.set(false);
            }),
            catchError((error: unknown) => {
              this.users.set([]);
              this.totalUsers.set(0);
              this.loadError.set(resolveErrorMessage(error));
              this.initialLoading.set(false);
              return EMPTY;
            }),
            finalize(() => {
              this.loading.set(false);
              if (this.clientCorrelationService.getClientActionId() === actionId) {
                this.clientCorrelationService.completeAction();
              }
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();

    effect(() => {
      const error = this.loadError();
      if (isNotEmpty(error)) {
        this.toastService.enqueue({
          type: 'error',
          content: error!,
        });
      }
    });
  }

  ngOnInit(): void {
    this.loadUsers();
  }

  onGlobalSearch(value: string): void {
    this.globalSearch.set(value.trim());
    this.scheduleFilteredLoad();
  }

  onTextFilterChange(field: string, value: TpInputValue): void {
    if (!this.isUserFilterField(field)) return;

    this.textFilters.update((filters) => ({
      ...filters,
      [field]: typeof value === 'string' ? value : value === null ? '' : String(value),
    }));
    this.scheduleFilteredLoad();
  }

  onStatusFilterChange(values: TpSelectOption[] | boolean, option?: string): void {
    const selected = this.statusFilters();
    const next =
      typeof values === 'boolean'
        ? option === undefined
          ? values
            ? [...this.statusOptions]
            : []
          : values
            ? [...new Set([...selected, option])]
            : selected.filter((value) => value !== option)
        : values.filter((value): value is string => typeof value === 'string');
    this.statusFilters.set(next);
    this.scheduleFilteredLoad();
  }

  onGenderFilterChange(values: TpSelectOption[] | boolean, option?: string): void {
    const selected = this.genderFilters();
    const next =
      typeof values === 'boolean'
        ? option === undefined
          ? values
            ? [...this.genderOptions]
            : []
          : values
            ? [...new Set([...selected, option])]
            : selected.filter((value) => value !== option)
        : values.filter((value): value is string => typeof value === 'string');
    this.genderFilters.set(next);
    this.scheduleFilteredLoad();
  }

  onRoleFilterChange(values: TpSelectOption[] | boolean, option?: string): void {
    const selected = this.roleFilters();
    const next =
      typeof values === 'boolean'
        ? option === undefined
          ? values
            ? [...this.roleOptions]
            : []
          : values
            ? [...new Set([...selected, option])]
            : selected.filter((value) => value !== option)
        : values.filter((value): value is string => typeof value === 'string');
    this.roleFilters.set(next);
    this.scheduleFilteredLoad();
  }

  applyBirthDateFilter(filter: BirthDateFilterValue): void {
    this.birthDateFilter.set(filter);
    this.scheduleFilteredLoad();
  }

  clearBirthDateFilter(): void {
    if (this.birthDateFilter() !== null) {
      this.birthDateFilter.set(null);
      this.scheduleFilteredLoad();
    }
  }

  onPaginationChange(change: TpTablePageChange): void {
    this.currentPage.set(change.page);
    this.pageSize.set(change.pageSize);
    this.loadUsers();
  }

  onSortChange(sort: TpTableSort | null): void {
    this.activeSort.set(sort);
    this.currentPage.set(1);
    this.loadUsers();
  }

  reloadUsers(): void {
    this.loadUsers();
  }

  textFilterValue(field: string): string {
    return this.isUserFilterField(field) ? (this.textFilters()[field] ?? '') : '';
  }

  columnTitle(key: string): string {
    return this.columns.find((column) => column.key === key)?.title ?? key;
  }

  private scheduleFilteredLoad(): void {
    this.currentPage.set(1);
    this.filterChanges.next();
  }

  private isUserFilterField(field: string): field is UserFilterField {
    return ['firstName', 'lastName', 'userName', 'email'].includes(field);
  }

  private loadUsers(): void {
    const request = this.buildUsersRequest();
    this.userRequests.next(request);
  }

  private buildUsersRequest(): GetUsersRequest {
    const filterCriteria = this.buildFilterCriteria();
    const sort = this.activeSort();
    const request: GetUsersRequest = {
      currentPage: this.currentPage(),
      itemsPerPage: this.pageSize(),
      searchGlobalText: this.globalSearch().trim() || undefined,
      timeZoneId: resolveTimeZoneId(),
      filterCriteria,
      sortFields: sort
        ? [
            {
              fieldName: sort.key,
              isAscending: sort.direction === 'asc',
            },
          ]
        : [],
    };

    return request;
  }

  private buildFilterCriteria(): FilterCriterionRequest[] {
    const criteria: FilterCriterionRequest[] = Object.entries(this.textFilters())
      .filter((entry): entry is [UserFilterField, string] => !!entry[1]?.trim())
      .map(([fieldName, value]) => ({
        fieldName,
        operator: FilterOperator.StartsWith,
        values: [value.trim()],
      }));

    const statuses = this.statusFilters();
    if (statuses.length > 0) {
      criteria.push({
        fieldName: 'status',
        operator: FilterOperator.Equals,
        values: statuses,
      });
    }

    const genders = this.genderFilters();
    if (genders.length > 0) {
      criteria.push({
        fieldName: 'sex',
        operator: FilterOperator.Equals,
        values: genders,
      });
    }

    const roles = this.roleFilters();
    if (roles.length > 0) {
      criteria.push({
        fieldName: 'role.displayName',
        operator: FilterOperator.Equals,
        values: roles,
      });
    }

    const birthDateFilter = this.birthDateFilter();
    if (birthDateFilter?.mode === 'exact') {
      const exactParts: Array<[number | null, TemporalPartType]> = [
        [birthDateFilter.date, TemporalPartType.Date],
        [birthDateFilter.month, TemporalPartType.Month],
        [birthDateFilter.year, TemporalPartType.Year],
      ];

      for (const [value, temporalPartType] of exactParts) {
        if (value === null) continue;
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.Equals,
          values: [String(value)],
          dateTimeFilterOptions: { offsetMinutes: 0, temporalPartType },
        });
      }
    } else if (birthDateFilter?.mode === 'range') {
      if (birthDateFilter.fromDate !== null) {
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.GreaterThanOrEquals,
          values: [formatDateOnly(birthDateFilter.fromDate)],
        });
      }

      if (birthDateFilter.toDate !== null) {
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.LessThanOrEquals,
          values: [formatDateOnly(birthDateFilter.toDate)],
        });
      }
    } else if (birthDateFilter?.mode === 'age') {
      const today = todayDate();

      if (birthDateFilter.fromAge !== null) {
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.LessThanOrEquals,
          values: [formatDateOnly(shiftDateByYears(today, -birthDateFilter.fromAge))],
        });
      }

      if (birthDateFilter.toAge !== null) {
        const oldestBirthDate = shiftDateByYears(today, -(birthDateFilter.toAge + 1));
        oldestBirthDate.setDate(oldestBirthDate.getDate() + 1);
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.GreaterThanOrEquals,
          values: [formatDateOnly(oldestBirthDate)],
        });
      }
    }

    return criteria;
  }
}
