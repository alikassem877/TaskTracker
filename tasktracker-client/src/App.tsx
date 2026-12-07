import { useEffect, useState } from "react";

import {
  getTasks,
  createTask,
  deleteTask as deleteTaskRequest,
  completeTask,
  reopenTask,
} from "./api/taskApi";

import TaskForm from "./components/TaskForm";
import TaskList from "./components/TaskList";
import AuthForm from "./components/AuthForm";

import { useAuth } from "./auth/AuthContext";
import { ApiError } from "./api/api";

import type { TaskItem, Priority } from "./types";

type TaskFilter = "All" | "Active" | "Done";

const FILTERS: TaskFilter[] = ["All", "Active", "Done"];

function App() {
  const { token, logout } = useAuth();

  const [tasks, setTasks] = useState<TaskItem[]>([]);
  const [filter, setFilter] = useState<TaskFilter>("All");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;
  const totalPages = Math.ceil(totalCount / pageSize);

  const handleMutationError = (err: unknown) => {
    if (err instanceof ApiError && err.status === 401) {
      logout();
      return;
    }

    setError(err instanceof Error ? err.message : "Operation failed.");
  };

  // Load tasks from the API
  useEffect(() => {
    if (!token) return;
    const authToken = token;

    const controller = new AbortController();

    async function loadTasks() {
      setLoading(true);
      setError("");

      try {
        const result = await getTasks(
          authToken,
          {
            page,
            pageSize,
            isDone:
              filter === "Active"
                ? false
                : filter === "Done"
                  ? true
                  : undefined,
          },
          controller.signal,
        );

        setTasks(result.items);
        setTotalCount(result.totalCount);
      } catch (err) {
        if (controller.signal.aborted) return;

        if (err instanceof ApiError && err.status === 401) {
          logout();
          return;
        }

        setError(err instanceof Error ? err.message : "Failed to load tasks.");
      } finally {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      }
    }

    void loadTasks();

    return () => controller.abort();
  }, [token, logout, filter, page]);

  // Add task
  const addTask = async (title: string, priority: Priority) => {
    try {
      const newTask = await createTask(title, priority, token!);

      setTasks((previous) => [...previous, newTask]);
      setTotalCount((previous) => previous + 1);
      setError("");
    } catch (err) {
      handleMutationError(err);
    }
  };

  // Complete or reopen task
  const toggleTask = async (id: number) => {
    const task = tasks.find((item) => item.id === id);

    if (!task) return;

    try {
      if (task.isDone) {
        await reopenTask(id, token!);
      } else {
        await completeTask(id, token!);
      }

      setTasks((previous) =>
        previous.map((item) =>
          item.id === id ? { ...item, isDone: !item.isDone } : item,
        ),
      );

      setError("");
    } catch (err) {
      handleMutationError(err);
    }
  };

  // Delete task
  const deleteTask = async (id: number) => {
    try {
      await deleteTaskRequest(id, token!);

      setTasks((previous) => previous.filter((item) => item.id !== id));

      setTotalCount((previous) => Math.max(0, previous - 1));
      setError("");
    } catch (err) {
      handleMutationError(err);
    }
  };

  if (!token) {
    return <AuthForm />;
  }

  return (
    <div>
      <h1>Task Tracker</h1>

      <button onClick={logout}>Logout</button>

      <TaskForm onAddTask={addTask} />

      <div>
  {FILTERS.map((option) => (
    <button
      key={option}
      onClick={() => {
        setFilter(option);
        setPage(1);
      }}
      aria-pressed={filter === option}
      style={{
        fontWeight: filter === option ? "bold" : "normal",
        backgroundColor: filter === option ? "#dbeafe" : "white",
      }}
    >
      {option}
    </button>
  ))}
</div>

      <p>
        {filter === "Done"
          ? `${totalCount} completed tasks`
          : filter === "Active"
            ? `${totalCount} active tasks`
            : `${totalCount} total tasks`}
      </p>

      {loading && <p>Loading tasks...</p>}

      {error && <p role="alert">{error}</p>}

      {!loading && !error && tasks.length === 0 && (
        <p>
          {filter === "All"
            ? "No tasks yet. Add your first task!"
            : "No tasks match this filter."}
        </p>
      )}

      {!loading && !error && tasks.length > 0 && (
        <TaskList tasks={tasks} onToggle={toggleTask} onDelete={deleteTask} />
      )}

      {!loading && !error && totalPages > 0 && (
        <div>
          <button
            onClick={() => setPage((previous) => previous - 1)}
            disabled={page <= 1}
          >
            Previous
          </button>

          <span>
            {" "}
            Page {page} of {totalPages}{" "}
          </span>

          <button
            onClick={() => setPage((previous) => previous + 1)}
            disabled={page >= totalPages}
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
}

export default App;
