import { useState } from 'react';
import type { SalesTrendPointDto } from '../../types/admin';
import { formatCurrencyTRY } from '../../utils/formatters';

interface SalesTrendChartProps {
  points: SalesTrendPointDto[];
}

export function SalesTrendChart({ points }: SalesTrendChartProps) {
  const [hoveredIdx, setHoveredIdx] = useState<number | null>(null);

  const maxAmount = Math.max(...points.map((p) => p.totalAmount), 1000);
  const totalPeriodAmount = points.reduce((sum, p) => sum + p.totalAmount, 0);
  const totalPeriodOrders = points.reduce((sum, p) => sum + p.orderCount, 0);
  const activePoint = hoveredIdx !== null ? points[hoveredIdx] : null;

  return (
    <div
      className="flex h-full flex-col justify-between border p-5 shadow-xs"
      style={{
        backgroundColor: 'var(--bg-surface)',
        borderColor: 'var(--border-color)',
        borderRadius: 'var(--radius-card)'
      }}
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div>
          <h3 className="text-base font-bold">Son 14 Günlük Satış Trendi</h3>
          <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
            İptal edilen siparişler hariç günlük sipariş tutarları
          </p>
        </div>

        <div
          className="border px-3 py-1.5 text-right text-xs"
          style={{
            backgroundColor: 'var(--bg-muted)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          {activePoint ? (
            <>
              <p className="font-bold" style={{ color: 'var(--accent-primary)' }}>
                {activePoint.dateLabel} • {activePoint.orderCount} sipariş
              </p>
              <p className="font-semibold">{formatCurrencyTRY(activePoint.totalAmount)}</p>
            </>
          ) : (
            <>
              <p style={{ color: 'var(--text-secondary)' }}>14 Gün Toplam ({totalPeriodOrders} sipariş)</p>
              <p className="font-bold">{formatCurrencyTRY(totalPeriodAmount)}</p>
            </>
          )}
        </div>
      </div>

      <div className="mt-6 flex h-48 items-end gap-1.5 sm:gap-2">
        {points.map((pt, idx) => {
          const heightPct = pt.totalAmount > 0 ? Math.max(8, Math.round((pt.totalAmount / maxAmount) * 100)) : 3;
          const isActive = hoveredIdx === idx;
          const showLabel = idx === 0 || idx === points.length - 1 || idx % 3 === 0 || isActive;

          return (
            <div
              key={pt.isoDate}
              onMouseEnter={() => setHoveredIdx(idx)}
              onMouseLeave={() => setHoveredIdx(null)}
              className="group flex h-full flex-1 cursor-pointer flex-col items-center justify-end gap-1.5"
            >
              <div className="flex h-full w-full items-end justify-center">
                <div
                  className="w-full max-w-6 transition-all duration-150"
                  style={{
                    height: `${heightPct}%`,
                    backgroundColor:
                      pt.totalAmount > 0
                        ? isActive
                          ? 'var(--accent-hover)'
                          : 'var(--accent-primary)'
                        : 'var(--bg-muted)',
                    opacity: pt.totalAmount > 0 ? 1 : 0.65,
                    borderTopLeftRadius: 'var(--radius-btn)',
                    borderTopRightRadius: 'var(--radius-btn)'
                  }}
                />
              </div>
              <span
                className="h-4 whitespace-nowrap text-[10px]"
                style={{
                  color: isActive ? 'var(--accent-primary)' : 'var(--text-secondary)',
                  fontWeight: isActive ? 700 : 400
                }}
              >
                {showLabel ? pt.dateLabel : ''}
              </span>
            </div>
          );
        })}
      </div>
    </div>
  );
}
