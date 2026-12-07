import {
  createContext,
  useContext,
  useState,
  useMemo,
  useEffect,
  useCallback,
  type ReactNode,
} from "react";

import { queryClient, } from "../queryClient";

interface AuthContextValue {
  token: string | null;
  userId: number | null;
  login: (token: string, userId: number) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(null);
  const [userId, setUserId] = useState<number | null>(null);

  const login = useCallback((newToken: string, newUserId: number) => {
    setToken(newToken);
    setUserId(newUserId);
  }, []);

  const logout = useCallback(() => {
    queryClient.clear();
    setToken(null);
    setUserId(null);
  }, []);

  const value = useMemo(
    () => ({ token, userId, login, logout }),
    [token, userId, login, logout],
  );

  return (
    <AuthContext.Provider value={value}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used within AuthProvider.");
  }

  return context;
}