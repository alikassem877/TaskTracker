
import { useEffect, useState } from "react";

import TaskForm from "../components/TaskForm";
import TaskList from "../components/TaskList";

import { useAuth } from "../auth/AuthContext";
import { useTasks } from "../hooks/useTasks";
import { useTaskMutations } from "../hooks/useTaskMutations";

import { setUnauthorizedHandler } from "../queryClient";

import type { TaskFilter } from "../hooks/useTasks";

const FILTERS: TaskFilter[] = ["All", "Active", "Done"];

export default function TasksPage() {
  const { logout } = useAuth();

  const [filter, setFilter] = useState<TaskFilter>("All");
  const [page, setPage] = useState(1);

  const pageSize = 10;

  // Fetch tasks using TanStack Query
  const {
    data,
    isLoading,
    isFetching,
    error: queryError,
  } = useTasks({ page, pageSize, filter });

  // Task mutations
  const { addTask, deleteTask, toggleTask } = useTaskMutations();

  // Derived data
  const tasks = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.ceil(totalCount / pageSize);

  const mutationError =
    addTask.error ?? deleteTask.error ?? toggleTask.error;

  const error = queryError ?? mutationError;

  // Global unauthorized handling
  useEffect(() => {
    setUnauthorizedHandler(logout);

    return () => setUnauthorizedHandler(null);
  }, [logout]);

  // Keep pagination within valid bounds after deletion
  useEffect(() => {
    if (totalPages > 0 && page > totalPages) {
      setPage(totalPages);
    } else if (totalPages === 0 && page > 1) {
      setPage(1);
    }
  }, [page, totalPages]);

  // Render
  return (
    <div>
      <h1>Task Tracker</h1>

      <button onClick={logout}>Logout</button>

      <TaskForm
        onAddTask={(title, priority) => {
          addTask.mutate({ title, priority });
        }}
      />

      {/* Task filters */}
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

      {/* Task counter */}
      <p>
        {filter === "Done"
          ? `${totalCount} completed tasks`
          : filter === "Active"
            ? `${totalCount} active tasks`
            : `${totalCount} total tasks`}
      </p>

      {/* Loading and errors */}
      {isLoading && <p>Loading tasks...</p>}

      {isFetching && !isLoading && <p>Updating tasks...</p>}

      {error && <p role="alert">{error.message}</p>}

      {/* Empty state */}
      {!isLoading && !error && tasks.length === 0 && (
        <p>
          {filter === "All"
            ? "No tasks yet. Add your first task!"
            : "No tasks match this filter."}
        </p>
      )}

      {/* Task list */}
      {tasks.length > 0 && (
        <TaskList
          tasks={tasks}
          onToggle={(id) => {
            const task = tasks.find((item) => item.id === id);

            if (task) {
              toggleTask.mutate({
                id,
                isDone: task.isDone,
              });
            }
          }}
          onDelete={(id) => {
            deleteTask.mutate(id);
          }}
        />
      )}

      {/* Pagination */}
      {totalPages > 0 && (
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
