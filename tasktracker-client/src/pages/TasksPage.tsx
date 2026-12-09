
import { useEffect, useState } from "react";
import { useSearchParams } from "react-router";

import TaskForm from "../components/TaskForm";
import TaskList from "../components/TaskList";

import { useAuth } from "../auth/AuthContext";
import { useTasks } from "../hooks/useTasks";
import { useTaskMutations } from "../hooks/useTaskMutations";
import { useProjects } from "../hooks/useProjects";

import type { TaskFilter } from "../hooks/useTasks";

const FILTERS: TaskFilter[] = ["All", "Active", "Done"];

export default function TasksPage() {
  const { logout } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();

  const rawFilter = searchParams.get("filter");

  const filter: TaskFilter = FILTERS.includes(rawFilter as TaskFilter)
    ? (rawFilter as TaskFilter)
    : "All";

  const rawPage = Number(searchParams.get("page"));
  const page = Number.isInteger(rawPage) && rawPage > 0 ? rawPage : 1;

  const rawProjectId = Number(searchParams.get("projectId"));
  const projectId =
    Number.isInteger(rawProjectId) && rawProjectId > 0
      ? rawProjectId
      : undefined;

  const pageSize = 10;

  const [searchInput, setSearchInput] = useState(
    searchParams.get("search") ?? "",
  );

  // Keep the search input synchronized with browser navigation.
  useEffect(() => {
    setSearchInput(searchParams.get("search") ?? "");
  }, [searchParams]);

  // Debounce search updates by 300ms.
  useEffect(() => {
    const timeout = window.setTimeout(() => {
      const params = new URLSearchParams(searchParams);
      const trimmedSearch = searchInput.trim();

      if (trimmedSearch) {
        params.set("search", trimmedSearch);
      } else {
        params.delete("search");
      }

      params.delete("page");

      if (params.toString() !== searchParams.toString()) {
        setSearchParams(params);
      }
    }, 300);

    return () => window.clearTimeout(timeout);
  }, [searchInput, searchParams, setSearchParams]);

  const updateUrl = (
    newFilter: TaskFilter,
    newPage: number,
    newProjectId: number | undefined = projectId,
  ) => {
    const params = new URLSearchParams(searchParams);

    if (newFilter === "All") {
      params.delete("filter");
    } else {
      params.set("filter", newFilter);
    }

    if (newPage <= 1) {
      params.delete("page");
    } else {
      params.set("page", String(newPage));
    }

    if (newProjectId === undefined) {
      params.delete("projectId");
    } else {
      params.set("projectId", String(newProjectId));
    }

    setSearchParams(params);
  };

  const {
    data,
    isLoading,
    isFetching,
    error: queryError,
  } = useTasks({
    page,
    pageSize,
    filter,
    projectId,
    search: searchParams.get("search") ?? undefined,
  });

    const [showColdStartMessage, setShowColdStartMessage] = useState(false);

  useEffect(() => {
    if (!isLoading) {
      setShowColdStartMessage(false);
      return;
    }

    const timeout = window.setTimeout(() => {
      setShowColdStartMessage(true);
    }, 5000);

    return () => window.clearTimeout(timeout);
  }, [isLoading]);

  const { data: projects = [] } = useProjects();

  const { addTask, deleteTask, toggleTask } = useTaskMutations();

  const tasks = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.ceil(totalCount / pageSize);

  const mutationError =
    addTask.error ?? deleteTask.error ?? toggleTask.error;

  const error = queryError ?? mutationError;

  useEffect(() => {
    if (totalPages > 0 && page > totalPages) {
      updateUrl(filter, totalPages);
    } else if (totalPages === 0 && page > 1) {
      updateUrl(filter, 1);
    }
  }, [page, totalPages, filter]);

  return (
    <div>
      <h1>Task Tracker</h1>

      <button onClick={logout}>Logout</button>

      <TaskForm
        projects={projects}
        onAddTask={(title, priority, selectedProjectId) => {
          addTask.mutate({
            title,
            priority,
            projectId: selectedProjectId,
          });
        }}
      />

      <div>
        <label htmlFor="task-search">Search tasks</label>
        <input
          id="task-search"
          type="search"
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
          placeholder="Search by title..."
        />
      </div>

      <div>
        <label htmlFor="project-filter">Filter by project</label>
        <select
          id="project-filter"
          value={projectId ?? ""}
          onChange={(e) => {
            const value = e.target.value;
            updateUrl(
              filter,
              1,
              value ? Number(value) : undefined,
            );
          }}
        >
          <option value="">All projects</option>
          {projects.map((project) => (
            <option key={project.id} value={project.id}>
              {project.name}
            </option>
          ))}
        </select>
      </div>

      <div>
        {FILTERS.map((option) => (
          <button
            key={option}
            onClick={() => updateUrl(option, 1)}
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

      {isLoading && (
  <p role="status">
    {showColdStartMessage
      ? "Waking up the server. This can take up to a minute..."
      : "Loading tasks..."}
  </p>
)}

      {isFetching && !isLoading && <p>Updating tasks...</p>}

      {error && <p role="alert">{error.message}</p>}

      {!isLoading && !error && tasks.length === 0 && (
        <p>
          {filter === "All"
            ? "No tasks yet. Add your first task!"
            : "No tasks match this filter."}
        </p>
      )}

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
          onDelete={(id) => deleteTask.mutate(id)}
        />
      )}

      {totalPages > 0 && (
        <div>
          <button
            onClick={() => updateUrl(filter, page - 1)}
            disabled={page <= 1}
          >
            Previous
          </button>

          <span>
            {" "}
            Page {page} of {totalPages}{" "}
          </span>

          <button
            onClick={() => updateUrl(filter, page + 1)}
            disabled={page >= totalPages}
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
}
