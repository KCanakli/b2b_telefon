import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { apiFetch, setAccessToken, tryRefreshSession } from '../services/apiClient';
import type { ThemeKey } from '../themes/themes';
import type { AuthResponse, AuthUser } from '../types/auth';
import { useTheme } from './ThemeContext';

interface AuthContextValue {
  user: AuthUser | null;
  isLoading: boolean;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<AuthUser>;
  logout: () => Promise<void>;
  updateTheme: (themeKey: ThemeKey) => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const { setThemeLocal, applyThemeFromServer } = useTheme();

  useEffect(() => {
    let active = true;

    (async () => {
      const session = await tryRefreshSession();
      if (!active) return;

      if (session) {
        setUser(session.user);
        applyThemeFromServer(session.user.preferredTheme);
      } else {
        setUser(null);
      }
      setIsLoading(false);
    })();

    return () => {
      active = false;
    };
  }, [applyThemeFromServer]);

  const login = useCallback(
    async (email: string, password: string): Promise<AuthUser> => {
      const response = await apiFetch<AuthResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password })
      });

      setAccessToken(response.accessToken);
      setUser(response.user);
      applyThemeFromServer(response.user.preferredTheme);
      return response.user;
    },
    [applyThemeFromServer]
  );

  const logout = useCallback(async () => {
    try {
      await apiFetch<void>('/api/auth/logout', { method: 'POST' }, false);
    } finally {
      setAccessToken(null);
      setUser(null);
    }
  }, []);

  const updateTheme = useCallback(
    async (themeKey: ThemeKey) => {
      setThemeLocal(themeKey);

      if (user) {
        const updatedUser = await apiFetch<AuthUser>('/api/auth/theme', {
          method: 'PATCH',
          body: JSON.stringify({ theme: themeKey })
        });
        setUser(updatedUser);
      }
    },
    [setThemeLocal, user]
  );

  return (
    <AuthContext.Provider
      value={{
        user,
        isLoading,
        isAuthenticated: user !== null,
        login,
        logout,
        updateTheme
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth yalnızca AuthProvider içinde kullanılabilir.');
  }
  return ctx;
}
