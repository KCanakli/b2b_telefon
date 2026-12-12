import { useState } from 'react';
import type { OrderStatusStatDto } from '../../types/admin';
import { formatCurrencyTRY, getOrderStatusTone } from '../../utils/formatters';

interface StatusDistributionChartProps {
  items: OrderStatusStatDto[];
}

export function StatusDistributionChart({ items }: StatusDistributionChartProps) {
  const [hoveredCode, setHoveredCode] = useState<number | null>(null);

  const totalCount = items.reduce((acc, item) => acc + item.count, 0);
  const hovered = items.find((i) => i.statusCode === hoveredCode) ?? null;

  const size = 190;
  const strokeWidth = 26;
  const radius = (size - strokeWidth) / 2;
  const circumference = 2 * Math.PI * radius;

  let cumulativeOffset = 0;

  return (
    <div
      className="flex h-full flex-col justify-between border p-5 shadow-xs"
      style={{
        backgroundColor: 'var(--bg-surface)',
        borderColor: 'var(--border-color)',
        borderRadius: 'var(--radius-card)'
      }}
    >
      <div>
        <h3 className="text-base font-bold">Sipariş Durum Dağılımı</h3>
        <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
          7 yaşam döngüsü aşamasına göre canlı sipariş kırılımı
        </p>
      </div>

      <div className="mt-4 flex flex-col items-center gap-5 sm:flex-row sm:items-center">
        <div className="relative shrink-0">
          <svg width={size} height={size} viewBox={`0 0 ${size} ${size}`} className="-rotate-90">
            <circle
              cx={size / 2}
              cy={size / 2}
              r={radius}
              fill="none"
              stroke="var(--bg-muted)"
              strokeWidth={strokeWidth}
            />
            {totalCount > 0 &&
              items.map((item) => {
                if (item.count === 0) return null;
                const fraction = item.count / totalCount;
                const segmentLen = fraction * circumference;
                const dashOffset = -cumulativeOffset;
                cumulativeOffset += segmentLen;
                const tone = getOrderStatusTone(item.statusCode);
                const isActive = hoveredCode === item.statusCode;

                return (
                  <circle
                    key={item.statusCode}
                    cx={size / 2}
                    cy={size / 2}
                    r={radius}
                    fill="none"
                    stroke={tone.color}
                    strokeWidth={isActive ? strokeWidth + 4 : strokeWidth}
                    strokeDasharray={`${segmentLen} ${circumference}`}
                    strokeDashoffset={dashOffset}
                    className="cursor-pointer transition-all duration-150"
                    onMouseEnter={() => setHoveredCode(item.statusCode)}
                    onMouseLeave={() => setHoveredCode(null)}
                  />
                );
              })}
          </svg>

          <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center px-4 text-center">
            <span className="text-2xl font-extrabold leading-none">
              {hovered ? hovered.count : totalCount}
            </span>
            <span
              className="mt-1 line-clamp-2 text-[11px] font-medium"
              style={{ color: 'var(--text-secondary)' }}
            >
              {hovered ? hovered.statusLabel : 'Toplam Sipariş'}
            </span>
            {hovered && (
              <span className="mt-0.5 text-[10px] font-semibold" style={{ color: 'var(--accent-primary)' }}>
                {formatCurrencyTRY(hovered.totalAmount)}
              </span>
            )}
          </div>
        </div>

        <ul className="w-full flex-1 space-y-2">
          {items.map((item) => {
            const tone = getOrderStatusTone(item.statusCode);
            const pct = totalCount > 0 ? Math.round((item.count / totalCount) * 100) : 0;
            const isActive = hoveredCode === item.statusCode;

            return (
              <li
                key={item.statusCode}
                onMouseEnter={() => setHoveredCode(item.statusCode)}
                onMouseLeave={() => setHoveredCode(null)}
                className="flex cursor-pointer items-center justify-between gap-2 px-2.5 py-1.5 text-xs transition"
                style={{
                  backgroundColor: isActive ? 'var(--bg-muted)' : 'transparent',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <div className="flex min-w-0 items-center gap-2">
                  <span
                    className="h-2.5 w-2.5 shrink-0 rounded-full"
                    style={{ backgroundColor: tone.color }}
                  />
                  <span className="truncate font-medium">{item.statusLabel}</span>
                </div>
                <div className="flex shrink-0 items-center gap-2">
                  <span className="font-bold">{item.count}</span>
                  <span className="w-9 text-right" style={{ color: 'var(--text-secondary)' }}>
                    %{pct}
                  </span>
                </div>
              </li>
            );
          })}
        </ul>
      </div>
    </div>
  );
}
