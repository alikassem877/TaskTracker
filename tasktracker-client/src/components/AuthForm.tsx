import "./AuthForm.css";
import { useState } from "react";
import type { FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router";
import { loginUser, registerUser } from "../api/authApi";
import { useAuth } from "../auth/useAuth";

export default function AuthForm() {
  const { login } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();

  const isRegistering = location.pathname === "/register";

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setLoading(true);

    try {
      if (isRegistering) {
        await registerUser(email, password);
      }

      const response = await loginUser(email, password);
      login(response.token, response.id);

      const from = (
        location.state as {
          from?: {
            pathname?: string;
            search?: string;
            hash?: string;
          };
        } | null
      )?.from;

      const destination = from
        ? `${from.pathname ?? "/"}${from.search ?? ""}${from.hash ?? ""}`
        : "/";

      navigate(destination, { replace: true });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Authentication failed.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="auth-container">
      <h1>{isRegistering ? "Create Account" : "Login"}</h1>

      <form className="auth-form" onSubmit={handleSubmit}>
        <label htmlFor="email">Email</label>
        <input
          id="email"
          type="email"
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          required
        />

        <label htmlFor="password">Password</label>
        <input
          id="password"
          type="password"
          value={password}
          onChange={(event) => setPassword(event.target.value)}
          required
        />

        {error && <p role="alert">{error}</p>}

        <button className="auth-submit-button" type="submit" disabled={loading}>
          {loading ? "Please wait..." : isRegistering ? "Register" : "Login"}
        </button>
      </form>

      {isRegistering ? (
        <p>
          Already have an account? <Link to="/login">Login</Link>
        </p>
      ) : (
        <p>
          Need an account? <Link to="/register">Register</Link>
        </p>
      )}
    </section>
  );
}
