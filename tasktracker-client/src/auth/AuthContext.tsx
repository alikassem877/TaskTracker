import {
  useState,
  useMemo,
  useCallback,
  type ReactNode,
} from "react";

import { queryClient } from "../queryClient";
import { AuthContext } from "./AuthContextDefinition";

export interface AuthContextValue {
  token: string | null;
  userId: number | null;
  login: (token: string, userId: number) => void;
  logout: () => void;
}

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