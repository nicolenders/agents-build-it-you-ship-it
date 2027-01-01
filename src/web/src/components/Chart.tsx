import type { KeyFigure } from '../api/client';
import { useI18n } from '../i18n/i18n';

const SLOT = 72;
const HEIGHT = 200;
const LABEL = 20;
const MONTHS = 12;

/** One bar per month and a line for the target. The table next to it holds the same values. */
export function Chart({ figure }: { figure: KeyFigure }) {
  const { t, value, month } = useI18n();
  const values = figure.values.slice(-MONTHS);
  const numbers = [0, figure.target, ...values.map((v) => v.value)];
  const top = Math.max(...numbers);
  const bottom = Math.min(...numbers);
  const y = (n: number) => LABEL + ((top - n) / (top - bottom || 1)) * HEIGHT;
  const width = Math.max(SLOT * values.length, SLOT * 4);
  const height = HEIGHT + 2 * LABEL + 8;
  return (
    <svg className="chart" viewBox={`0 0 ${width} ${height}`} width={width} height={height} role="img" aria-label={t('values.chart', { name: figure.name })}>
      {values.map((v, index) => {
        const x = index * SLOT;
        const start = Math.min(y(v.value), y(0));
        const size = Math.abs(y(v.value) - y(0));
        // The number stands in the bar. A short bar has no room, so the number moves to the free side.
        const inside = size >= LABEL;
        const text = inside ? start + 16 : v.value < 0 ? start + size + 16 : start - 5;
        return (
          <g key={v.month}>
            <rect className="bar" x={x + 4} y={start} width={SLOT - 8} height={size} />
            <text className={inside ? 'in-bar' : undefined} x={x + SLOT / 2} y={text} textAnchor="middle">{value(v.value, figure.unit)}</text>
            <text x={x + SLOT / 2} y={height - 4} textAnchor="middle">{month(v.month, 'short')}</text>
          </g>
        );
      })}
      <line className="axis" x1="0" x2={width} y1={y(0)} y2={y(0)} />
      <line className="target" x1="0" x2={width} y1={y(figure.target)} y2={y(figure.target)} />
      <text x={width} y={y(figure.target) - 6} textAnchor="end">{t('values.target', { target: value(figure.target, figure.unit) })}</text>
    </svg>
  );
}
