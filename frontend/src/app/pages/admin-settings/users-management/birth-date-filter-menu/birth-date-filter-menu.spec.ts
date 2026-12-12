import { TestBed } from '@angular/core/testing';
import { BirthDateFilterMenu } from './birth-date-filter-menu';

describe('BirthDateFilterMenu', () => {
  it('validates a date range across months in chronological order', () => {
    TestBed.overrideComponent(BirthDateFilterMenu, { set: { template: '' } });
    const fixture = TestBed.createComponent(BirthDateFilterMenu);
    fixture.detectChanges();
    const component = fixture.componentInstance as unknown as {
      setFromDate(value: Date | null): void;
      setToDate(value: Date | null): void;
      dateRangeInvalid(): boolean;
    };

    component.setFromDate(new Date(2020, 0, 31));
    component.setToDate(new Date(2020, 1, 1));
    expect(component.dateRangeInvalid()).toBe(false);

    component.setFromDate(new Date(2020, 1, 1));
    component.setToDate(new Date(2020, 0, 31));
    expect(component.dateRangeInvalid()).toBe(true);
  });
});
