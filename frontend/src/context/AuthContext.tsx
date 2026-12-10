import React, { createContext, useContext, useEffect, useState } from 'react';
import { apiFetch, getToken, setToken } from '../api/client';

export interface UserInfo {
  id: number;
  email: string;
  role: 'Admin' | 'Student';
  name?: string;
  dept?: string;
  college?: string;
  year?: string;
  batch?: string;
  isProfileComplete: boolean;
}

interface AuthContextValue {
  user: UserInfo | null;
  loading: boolean;
  setSession: (token: string, user: UserInfo) => void;
  updateUser: (user: UserInfo) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<UserInfo | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const token = getToken();
    if (!token) {
      setLoading(false);
      return;
    }

    apiFetch<UserInfo>('/auth/me')
      .then((u) => setUser(u))
      .catch(() => {
        setToken(null);
        setUser(null);
      })
      .finally(() => setLoading(false));
  }, []);

  const setSession = (token: string, u: UserInfo) => {
    setToken(token);
    setUser(u);
  };

  const updateUser = (u: UserInfo) => setUser(u);

  const logout = () => {
    setToken(null);
    setUser(null);
  };

  return (
    <AuthContext.Provider value={{ user, loading, setSession, updateUser, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
