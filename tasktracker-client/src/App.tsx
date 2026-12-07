import { Route, Routes } from "react-router";
import AuthForm from "./components/AuthForm";
import { ProtectedRoute, GuestRoute } from "./routes/ProtectedRoute";
import TasksPage from "./pages/TasksPage";

function NotFound() {
  return <h1>404 - Page not found</h1>;
}

export default function App() {
  return (
    <Routes>
      <Route element={<GuestRoute />}>
        <Route path="/login" element={<AuthForm />} />
        <Route path="/register" element={<AuthForm />} />
      </Route>

      <Route element={<ProtectedRoute />}>
        <Route path="/" element={<TasksPage />} />
        <Route path="/settings" element={<h1>Settings page</h1>} />
      </Route>

      <Route path="*" element={<NotFound />} />
    </Routes>
  );
}