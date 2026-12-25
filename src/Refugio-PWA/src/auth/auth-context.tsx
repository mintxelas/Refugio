import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { authApi } from '@shared/api/auth';
import { ApiError } from '@shared/api/client';
import type { AuthUser } from '@shared/types';

interface AuthValue {
  user: AuthUser | null;
  loading: boolean;
  /** False when the credentials are wrong; throws on any other failure. */
  login(email: string, password: string): Promise<boolean>;
  logout(): Promise<void>;
  /** The server said 401: the session is gone, show the login screen. */
  expire(): void;
}

const AuthContext = createContext<AuthValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    authApi.me()
      .then(setUser)
      .catch(() => setUser(null))
      .finally(() => setLoading(false));
  }, []);

  const login = async (email: string, password: string) => {
    try {
      setUser(await authApi.login(email, password));
      return true;
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) return false;
      throw e;
    }
  };

  const logout = async () => {
    try { await authApi.logout(); } catch { /* the session is dropped locally either way */ }
    setUser(null);
  };

  const expire = () => setUser(null);

  return (
    <AuthContext.Provider value={{ user, loading, login, logout, expire }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
