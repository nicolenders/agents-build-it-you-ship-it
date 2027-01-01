import { render } from '@testing-library/react';
import type { KeyFigure } from '../api/client';
import { addMonths } from '../i18n/format';
import { I18nProvider } from '../i18n/i18n';
import { Chart } from './Chart';

const figure = (...values: number[]): KeyFigure => ({
  id: '1', activityId: '1', activityTitle: 'Activity', name: 'Name', unit: '%', baseline: 0, target: 80,
  values: values.map((value, index) => ({ month: addMonths('2026-01', index), value, recordedBy: 'Mia Muster' })),
});

const heights = (...values: number[]) => {
  const { container } = render(<I18nProvider><Chart figure={figure(...values)} /></I18nProvider>);
  return [...container.querySelectorAll('.bar')].map((bar) => Number(bar.getAttribute('height')));
};

test('REQ-008-AC1 the height of a bar follows its value', () => {
  expect(heights(20, 40, 80)).toEqual([50, 100, 200]);
});

test('zero, negative values and values above the target stay in the picture', () => {
  for (const height of heights(0, -40, 120)) {
    expect(height).toBeGreaterThanOrEqual(0);
    expect(height).toBeLessThanOrEqual(200);
  }
});

test('only the last twelve months are drawn', () => {
  expect(heights(...Array.from({ length: 12 }, () => 1), 2)).toHaveLength(12);
});
