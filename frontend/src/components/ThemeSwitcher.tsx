import { useEffect, useRef, useState } from 'react';
import { Check, ChevronDown, Palette } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { useTheme } from '../contexts/ThemeContext';
import { THEMES, type ThemeKey } from '../themes/themes';

export function ThemeSwitcher() {
  const { theme } = useTheme();
  const { updateTheme } = useAuth();
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

  const activeMeta = THEMES.find((t) => t.key === theme) ?? THEMES[0];

  useEffect(() => {
    if (!open) return;

    const handleClickOutside = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false);
      }
    };

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
      }
    };

    document.addEventListener('mousedown', handleClickOutside);
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [open]);

  const selectTheme = (key: ThemeKey) => {
    setOpen(false);
    void updateTheme(key);
  };

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        aria-label="Tema seçimi"
        aria-expanded={open}
        aria-haspopup="listbox"
        onClick={() => setOpen((prev) => !prev)}
        className="inline-flex cursor-pointer items-center gap-2 border px-2.5 py-1.5 text-xs font-semibold shadow-xs transition hover:opacity-90"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: open ? 'var(--accent-primary)' : 'var(--border-color)',
          borderRadius: 'var(--radius-btn)',
          color: 'var(--text-primary)'
        }}
      >
        <Palette className="h-3.5 w-3.5 shrink-0" style={{ color: 'var(--accent-primary)' }} />
        <span
          className="h-2.5 w-2.5 shrink-0 rounded-full"
          style={{ backgroundColor: activeMeta.previewPrimary }}
        />
        <span className="hidden sm:inline">{activeMeta.name}</span>
        <ChevronDown className="h-3.5 w-3.5 opacity-70" />
      </button>

      {open && (
        <div
          role="listbox"
          aria-label="5 Profesyonel Tema"
          className="absolute right-0 z-50 mt-2 w-72 max-w-[calc(100vw-2rem)] border p-2 shadow-xl"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)'
          }}
        >
          <p
            className="px-2.5 py-1.5 text-[11px] font-bold tracking-wide uppercase"
            style={{ color: 'var(--text-secondary)' }}
          >
            Arayüz Teması (5 Seçenek)
          </p>

          <div className="space-y-1">
            {THEMES.map((item) => {
              const selected = item.key === theme;
              return (
                <button
                  key={item.key}
                  type="button"
                  role="option"
                  aria-selected={selected}
                  onClick={() => selectTheme(item.key)}
                  className="flex w-full cursor-pointer items-center justify-between gap-2.5 border p-2 text-left transition hover:opacity-95"
                  style={{
                    backgroundColor: selected ? 'var(--accent-soft)' : 'transparent',
                    borderColor: selected ? 'var(--accent-primary)' : 'transparent',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  <div className="flex min-w-0 items-center gap-2.5">
                    {/* 3-renkli mini tema paleti */}
                    <div
                      className="flex h-8 w-8 shrink-0 overflow-hidden border"
                      style={{
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      <span className="h-full w-2.5" style={{ backgroundColor: item.previewSidebar }} />
                      <span
                        className="flex flex-1 flex-col"
                        style={{ backgroundColor: item.previewBg }}
                      >
                        <span
                          className="h-2.5 w-full"
                          style={{ backgroundColor: item.previewPrimary }}
                        />
                        <span
                          className="m-1 flex-1 rounded-xs"
                          style={{ backgroundColor: item.previewSurface }}
                        />
                      </span>
                    </div>

                    <div className="min-w-0">
                      <p className="truncate text-xs font-bold" style={{ color: 'var(--text-primary)' }}>
                        {item.name}
                      </p>
                      <p className="truncate text-[10px]" style={{ color: 'var(--text-secondary)' }}>
                        {item.styleTag}
                      </p>
                    </div>
                  </div>

                  {selected && (
                    <Check className="h-4 w-4 shrink-0" style={{ color: 'var(--accent-primary)' }} />
                  )}
                </button>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}
