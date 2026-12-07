import { Navigate, Outlet, useLocation } from "react-router";
import { useAuth } from "../auth/AuthContext";

export function ProtectedRoute() {
  const { token } = useAuth();
  const location = useLocation();

  if (!token) {
    return (
      <Navigate
        to="/login"
        replace
        state={{ from: location }}
      />
    );
  }

  return <Outlet />;
}

export function GuestRoute() {
  const { token } = useAuth();
  const location = useLocation();

  if (!token) {
    return <Outlet />;
  }

  const from = location.state?.from;

  const pathname =
    typeof from?.pathname === "string" &&
    from.pathname.startsWith("/") &&
    !from.pathname.startsWith("//") &&
    from.pathname !== "/login" &&
    from.pathname !== "/register"
      ? from.pathname
      : "/";

  return (
    <Navigate
      to={{
        pathname,
        search: typeof from?.search === "string" ? from.search : "",
        hash: typeof from?.hash === "string" ? from.hash : "",
      }}
      replace
    />
  );
}