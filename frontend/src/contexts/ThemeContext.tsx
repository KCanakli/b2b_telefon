import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { THEMES, type ThemeKey } from '../themes/themes';

const THEME_STORAGE_KEY = 'b2b_telefon_theme';

interface ThemeContextValue {
  theme: ThemeKey;
  setThemeLocal: (themeKey: ThemeKey) => void;
  applyThemeFromServer: (serverTheme?: string | null) => void;
}

const ThemeContext = createContext<ThemeContextValue | null>(null);

function normalizeTheme(value?: string | null): ThemeKey {
  if (!value) return 'corporate-navy';
  const match = THEMES.find((t) => t.key === value.trim().toLowerCase());
  return match ? match.key : 'corporate-navy';
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setTheme] = useState<ThemeKey>(() =>
    normalizeTheme(localStorage.getItem(THEME_STORAGE_KEY))
  );

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem(THEME_STORAGE_KEY, theme);
  }, [theme]);

  const setThemeLocal = useCallback((themeKey: ThemeKey) => {
    setTheme(normalizeTheme(themeKey));
  }, []);

  const applyThemeFromServer = useCallback((serverTheme?: string | null) => {
    if (serverTheme && THEMES.some((t) => t.key === serverTheme.trim().toLowerCase())) {
      setTheme(normalizeTheme(serverTheme));
    }
  }, []);

  return (
    <ThemeContext.Provider value={{ theme, setThemeLocal, applyThemeFromServer }}>
      {children}
    </ThemeContext.Provider>
  );
}

export function useTheme(): ThemeContextValue {
  const ctx = useContext(ThemeContext);
  if (!ctx) {
    throw new Error('useTheme yalnızca ThemeProvider içinde kullanılabilir.');
  }
  return ctx;
}
