import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  TpChip,
  TpInput,
  TpInputAutocompleteMultiselect,
  TpInputFilter,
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
import { UserGender, UserStatus } from '../../../core/enums/users';
import { ChipMapping, FilterCriterionRequest } from '../../../core/models/common';
import { GetUsersRequest, UserListRole } from '../../../core/models/users';
import { ClientCorrelationService } from '../../../core/services/client-correlation-service';
import { ToastService } from '../../../core/services/toast-service';
import { UserService } from '../../../core/services/user-service';
import { isNotEmpty, resolveErrorMessage, resolveTimeZoneId } from '../../../core/utils/common';
import { DEFAULT_COLOR, DEFAULT_SELECT_ALL_LABEL } from './../../../core/constants/common';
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
    TpInputAutocompleteMultiselect,
    TpInputFilter,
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
  protected readonly DEFAULT_SELECT_ALL_LABEL = DEFAULT_SELECT_ALL_LABEL;

  readonly users = signal<UserListItem[]>([]);
  readonly totalUsers = signal(0);
  readonly currentPage = signal(1);
  readonly pageSize = signal(20);
  readonly globalSearch = signal('');
  readonly textFilters = signal<Partial<Record<UserFilterField, string>>>({});
  readonly roleFilters = signal<string[]>([]);
  readonly statusFilters = signal<string[]>([]);
  readonly genderFilters = signal<string[]>([]);
  readonly statusOptionSearch = signal('');
  readonly roleOptionSearch = signal('');
  readonly genderOptionSearch = signal('');
  readonly birthDateFilter = signal<BirthDateFilterValue | null>(null);
  readonly birthDateFilterOpen = signal(false);
  readonly birthDateFilterResetKey = signal(0);
  readonly birthDateFilterDisplay = computed(() => this.birthDateFilter()?.displayValue ?? '');
  readonly loading = signal(true);
  readonly initialLoading = signal(true);
  readonly loadError = signal<string | null>(null);
  readonly statusOptions = [UserStatus.Active, UserStatus.Inactive, UserStatus.Pending];
  readonly genderOptions = [UserGender.Male, UserGender.Female];
  readonly roleOptions = [RoleName.Admin, RoleName.Landlord, RoleName.Tenant];
  readonly filteredStatusOptions = computed(() =>
    this.filterSelectOptions(this.statusOptions, this.statusOptionSearch()),
  );
  readonly filteredGenderOptions = computed(() =>
    this.filterSelectOptions(this.genderOptions, this.genderOptionSearch()),
  );
  readonly filteredRoleOptions = computed(() =>
    this.filterSelectOptions(this.roleOptions, this.roleOptionSearch()),
  );

  getStatus(user: UserListItem): ChipMapping {
    const status = user.status.toLowerCase();
    if (status === UserStatus.Active.toLowerCase())
      return { color: 'emerald', displayValue: 'Đang kích hoạt' };
    if (status === UserStatus.Inactive.toLowerCase())
      return { color: 'red', displayValue: 'Bị vô hiệu' };
    if (status === UserStatus.Pending.toLowerCase())
      return { color: 'amber', displayValue: 'Đang chờ' };
    return DEFAULT_CHIP_MAPPING;
  }

  getRole(role: UserListRole): ChipMapping {
    const normalizedRoleCode = role.code.toLowerCase();
    if (normalizedRoleCode === RoleCode.Admin.toLowerCase())
      return { color: 'purple', displayValue: role.displayName };
    if (normalizedRoleCode === RoleCode.Landlord.toLowerCase())
      return { color: 'blue', displayValue: role.displayName };
    if (normalizedRoleCode === RoleCode.Tenant.toLowerCase())
      return { color: 'emerald', displayValue: role.displayName };
    return DEFAULT_CHIP_MAPPING;
  }

  getSex(user: UserListItem): ChipMapping {
    const sex = user.sex?.toLowerCase();
    if (sex === UserGender.Male.toLowerCase()) return { color: 'blue', displayValue: user.sex! };
    if (sex === UserGender.Female.toLowerCase()) return { color: 'amber', displayValue: user.sex! };
    return DEFAULT_CHIP_MAPPING;
  }

  protected dateOnlyAsUtc(value: string): string {
    return `${value}T00:00:00Z`;
  }

  private readonly activeSort = signal<TpTableSort>({
    key: 'userName',
    direction: 'asc',
  });

  private readonly columns: readonly TpTableColumn<UserListItem>[] = [
    { key: 'userName', title: 'Tên đăng nhập', sortable: true, width: '150px' },
    { key: 'email', title: 'Email', sortable: true, width: '250px' },
    { key: 'lastName', title: 'Họ', sortable: true, width: '140px' },
    { key: 'firstName', title: 'Tên', sortable: true, width: '140px' },
    { key: 'status', title: 'Trạng thái', sortable: true, width: '140px' },
    { key: 'role', title: 'Vai trò', sortable: false, width: '220px' },
    { key: 'birthDate', title: 'Ngày sinh', sortable: true, width: '300px' },
    { key: 'sex', title: 'Giới tính', sortable: true, width: '120px' },
  ];

  readonly tableData = computed<TpTableData<UserListItem>>(() => ({
    rows: this.users(),
    dataMode: 'server',
    totalRows: this.totalUsers(),
  }));

  readonly tableState = computed(() => ({ loading: { enabled: this.loading() } }));

  readonly tableConfig = computed<TpTableConfig<UserListItem>>(() => ({
    columns: this.columns,
    maxCellContentLength: 64,
    maxHeight: '65vh',
    rowHeight: '40px',
    loadingColor: DEFAULT_COLOR,
    emptyMessage: DEFAULT_TABLE_EMPTY_MESSAGE,
    filter: { enabled: true },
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

  onStatusFilterChange(values: TpSelectOption[]): void {
    this.statusFilters.set(values.filter((value): value is string => typeof value === 'string'));
    this.scheduleFilteredLoad();
  }

  onGenderFilterChange(values: TpSelectOption[]): void {
    this.genderFilters.set(values.filter((value): value is string => typeof value === 'string'));
    this.scheduleFilteredLoad();
  }

  onRoleFilterChange(values: TpSelectOption[]): void {
    this.roleFilters.set(values.filter((value): value is string => typeof value === 'string'));
    this.scheduleFilteredLoad();
  }

  onStatusOptionSearch(value: string): void {
    this.statusOptionSearch.set(value);
  }

  onGenderOptionSearch(value: string): void {
    this.genderOptionSearch.set(value);
  }

  onRoleOptionSearch(value: string): void {
    this.roleOptionSearch.set(value);
  }

  onBirthDateFilterMenuOpen(): void {
    this.birthDateFilterResetKey.update((key) => key + 1);
  }

  applyBirthDateFilter(filter: BirthDateFilterValue): void {
    this.birthDateFilter.set(filter);
    this.birthDateFilterOpen.set(false);
    this.scheduleFilteredLoad();
  }

  clearBirthDateFilter(): void {
    if (this.birthDateFilter() !== null) {
      this.birthDateFilter.set(null);
      this.scheduleFilteredLoad();
    }
    this.birthDateFilterOpen.set(false);
  }

  onPaginationChange(change: TpTablePageChange): void {
    this.currentPage.set(change.page);
    this.pageSize.set(change.pageSize);
    this.loadUsers();
  }

  onSortChange(sort: TpTableSort | null): void {
    if (!sort) return;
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
      sortFields: [
        {
          fieldName: sort.key,
          isAscending: sort.direction === 'asc',
        },
      ],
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
          values: [this.formatDateOnly(birthDateFilter.fromDate)],
        });
      }

      if (birthDateFilter.toDate !== null) {
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.LessThanOrEquals,
          values: [this.formatDateOnly(birthDateFilter.toDate)],
        });
      }
    } else if (birthDateFilter?.mode === 'age') {
      const today = this.todayDate();

      if (birthDateFilter.fromAge !== null) {
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.LessThanOrEquals,
          values: [this.formatDateOnly(this.shiftDateByYears(today, -birthDateFilter.fromAge))],
        });
      }

      if (birthDateFilter.toAge !== null) {
        const oldestBirthDate = this.shiftDateByYears(today, -(birthDateFilter.toAge + 1));
        oldestBirthDate.setDate(oldestBirthDate.getDate() + 1);
        criteria.push({
          fieldName: 'birthDate',
          operator: FilterOperator.GreaterThanOrEquals,
          values: [this.formatDateOnly(oldestBirthDate)],
        });
      }
    }

    return criteria;
  }

  private filterSelectOptions<T extends string>(
    options: readonly T[],
    query: string,
  ): readonly T[] {
    const normalizedQuery = query.trim().toLowerCase();
    return normalizedQuery
      ? options.filter((option) => option.toLowerCase().includes(normalizedQuery))
      : options;
  }

  private formatDateOnly(date: Date): string {
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }

  private todayDate(): Date {
    const now = new Date();
    return new Date(now.getFullYear(), now.getMonth(), now.getDate());
  }

  private shiftDateByYears(date: Date, yearOffset: number): Date {
    const year = date.getFullYear() + yearOffset;
    const month = date.getMonth();
    const day = Math.min(date.getDate(), new Date(year, month + 1, 0).getDate());
    return new Date(year, month, day);
  }
}
