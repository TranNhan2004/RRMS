import { formatDateOnly, shiftDateByYears, todayDate } from './common';

describe('date utilities', () => {
  it('formats local dates with padded month and day', () => {
    expect(formatDateOnly(new Date(2024, 0, 9, 23, 30))).toBe('2024-01-09');
  });

  it('returns the start of the current local day', () => {
    vi.useFakeTimers();
    try {
      vi.setSystemTime(new Date(2024, 5, 15, 18, 42));
      expect(todayDate()).toEqual(new Date(2024, 5, 15));
    } finally {
      vi.useRealTimers();
    }
  });

  it('shifts years and clamps leap day to the last day of February', () => {
    const date = new Date(2024, 1, 29);
    expect(shiftDateByYears(date, -1)).toEqual(new Date(2023, 1, 28));
    expect(shiftDateByYears(date, 4)).toEqual(new Date(2028, 1, 29));
    expect(date).toEqual(new Date(2024, 1, 29));
  });
});
