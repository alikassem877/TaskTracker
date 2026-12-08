
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router";

import { GuestRoute } from "./ProtectedRoute";

const authState = vi.hoisted(() => ({
  token: null as string | null,
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ token: authState.token }),
}));

function LocationProbe() {
  const location = useLocation();

  return (
    <output data-testid="location">
      {location.pathname}
      {location.search}
      {location.hash}
    </output>
  );
}

function renderRoutes(initialEntry: {
  pathname: string;
  state?: unknown;
}) {
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <Routes>
        <Route element={<GuestRoute />}>
          <Route path="/login" element={<h1>Login</h1>} />
          <Route path="/register" element={<h1>Register</h1>} />
        </Route>

        <Route path="/" element={<LocationProbe />} />
        <Route path="/settings" element={<LocationProbe />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe("GuestRoute", () => {
  beforeEach(() => {
    authState.token = "test-token";
  });

  it("redirects authenticated users to their originally requested settings URL", () => {
    renderRoutes({
      pathname: "/login",
      state: {
        from: {
          pathname: "/settings",
          search: "?tab=profile",
          hash: "#security",
        },
      },
    });

    expect(screen.getByTestId("location")).toHaveTextContent(
      "/settings?tab=profile#security",
    );
  });

  it.each(["/login", "/register", "//evil.com"])(
    "falls back to the home page for unsafe redirect path %s",
    (pathname) => {
      renderRoutes({
        pathname: "/login",
        state: {
          from: { pathname },
        },
      });

      expect(screen.getByTestId("location")).toHaveTextContent("/");
    },
  );
});
