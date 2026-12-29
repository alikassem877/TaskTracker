
import { useCallback, useEffect, useState } from "react";
import { NavLink, useSearchParams } from "react-router";
import {
  LayoutDashboard,
  ListTodo,
  CheckCircle2,
  FolderKanban,
  Search,
  Plus,
  LogOut,
  ChevronLeft,
  ChevronRight,
  Sparkles,
  Circle,
} from "lucide-react";

import TaskForm from "../components/TaskForm";
import TaskList from "../components/TaskList";

import { useAuth } from "../auth/useAuth";
import { useTasks } from "../hooks/useTasks";
import { useTaskMutations } from "../hooks/useTaskMutations";
import { useProjects } from "../hooks/useProjects";

import type { TaskFilter } from "../hooks/useTasks";

import "./TasksPage.css";

const FILTERS: TaskFilter[] = ["All", "Active", "Done"];
const PAGE_SIZE = 10;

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

  const search = searchParams.get("search") ?? "";

  const updateSearchUrl = useCallback(
    (searchValue: string) => {
      const params = new URLSearchParams(searchParams);
      const trimmedSearch = searchValue.trim();

      if (trimmedSearch) {
        params.set("search", trimmedSearch);
      } else {
        params.delete("search");
      }

      params.delete("page");

      if (params.toString() !== searchParams.toString()) {
        setSearchParams(params);
      }
    },
    [searchParams, setSearchParams],
  );

  const updateUrl = useCallback(
    (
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
    },
    [projectId, searchParams, setSearchParams],
  );

  const {
    data,
    isLoading,
    isFetching,
    error: queryError,
  } = useTasks({
    page,
    pageSize: PAGE_SIZE,
    filter,
    projectId,
    search: search || undefined,
  });

  const { data: projects = [] } = useProjects();

  const { addTask, deleteTask, toggleTask } = useTaskMutations();

  const tasks = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.ceil(totalCount / PAGE_SIZE);

  const mutationError =
    addTask.error ?? deleteTask.error ?? toggleTask.error;

  const error = queryError ?? mutationError;

  useEffect(() => {
    if (totalPages > 0 && page > totalPages) {
      updateUrl(filter, totalPages);
    } else if (totalPages === 0 && page > 1) {
      updateUrl(filter, 1);
    }
  }, [page, totalPages, filter, updateUrl]);

  const pageTitle =
    filter === "Done"
      ? "Completed tasks"
      : filter === "Active"
        ? "Active tasks"
        : "All tasks";

  return (
    <div className="dashboard-shell">
      <aside className="sidebar">
        <NavLink to="/" className="brand">
          <span className="brand-icon">
            <CheckCircle2 size={23} />
          </span>
          <span>TaskFlow</span>
        </NavLink>

        <div className="sidebar-section">
          <p className="sidebar-label">WORKSPACE</p>

          <NavLink to="/" end className="sidebar-link active">
            <LayoutDashboard size={18} />
            <span>Overview</span>
          </NavLink>

          <button
            className={`sidebar-link ${filter === "All" ? "selected" : ""}`}
            onClick={() => updateUrl("All", 1)}
          >
            <ListTodo size={18} />
            <span>All tasks</span>
            <span className="sidebar-count">{totalCount}</span>
          </button>

          <button
            className={`sidebar-link ${filter === "Active" ? "selected" : ""}`}
            onClick={() => updateUrl("Active", 1)}
          >
            <Circle size={18} />
            <span>In progress</span>
          </button>

          <button
            className={`sidebar-link ${filter === "Done" ? "selected" : ""}`}
            onClick={() => updateUrl("Done", 1)}
          >
            <CheckCircle2 size={18} />
            <span>Completed</span>
          </button>
        </div>

        <div className="sidebar-section">
          <p className="sidebar-label">MANAGE</p>

          <div className="sidebar-link">
            <FolderKanban size={18} />
            <span>Projects</span>
            <span className="sidebar-count">{projects.length}</span>
          </div>
        </div>

        <div className="sidebar-bottom">
          <div className="sidebar-user">
            <div className="user-avatar">T</div>
            <div className="user-info">
              <strong>My workspace</strong>
              <span>Personal account</span>
            </div>
          </div>

          <button className="logout-button" onClick={logout}>
            <LogOut size={17} />
            <span>Sign out</span>
          </button>
        </div>
      </aside>

      <main className="dashboard-main">
        <header className="topbar">
          <div className="breadcrumb">
            Workspace <span>/</span> Overview
          </div>

          <div className="topbar-right">
            <span className="status-indicator">
              <span />
              Workspace active
            </span>
          </div>
        </header>

        <div className="dashboard-content">
          <section className="welcome-section">
            <div>
              <div className="eyebrow">
                <Sparkles size={15} />
                YOUR PRODUCTIVITY SPACE
              </div>

              <h1>Good to see you.</h1>
              <p>Stay focused, organize your work, and get things done.</p>
            </div>

            <div className="welcome-decoration">
              <Sparkles size={30} />
            </div>
          </section>

          <section className="stats-grid">
            <article className="stat-card">
              <div className="stat-top">
                <span>Total tasks</span>
                <div className="stat-icon purple">
                  <ListTodo size={19} />
                </div>
              </div>
              <strong>{totalCount}</strong>
              <span className="stat-caption">Tasks in this view</span>
            </article>

            <article className="stat-card">
              <div className="stat-top">
                <span>Projects</span>
                <div className="stat-icon blue">
                  <FolderKanban size={19} />
                </div>
              </div>
              <strong>{projects.length}</strong>
              <span className="stat-caption">Available projects</span>
            </article>

            <article className="stat-card">
              <div className="stat-top">
                <span>Current page</span>
                <div className="stat-icon green">
                  <CheckCircle2 size={19} />
                </div>
              </div>
              <strong>{page} <small>/ {Math.max(totalPages, 1)}</small></strong>
              <span className="stat-caption">Task page navigation</span>
            </article>
          </section>

          <section className="task-workspace">
            <div className="workspace-heading">
              <div>
                <h2>Task workspace</h2>
                <p>Manage your tasks and keep your priorities clear.</p>
              </div>

              {isFetching && !isLoading && (
                <span className="updating-indicator">Updating...</span>
              )}
            </div>

            <div className="task-create-panel">
              <div className="panel-heading">
                <div className="panel-icon">
                  <Plus size={19} />
                </div>
                <div>
                  <h3>Create a task</h3>
                  <p>Add something important to your list.</p>
                </div>
              </div>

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
            </div>

            <div className="task-list-panel">
              <div className="task-list-heading">
                <div>
                  <h2>{pageTitle}</h2>
                  <p>{totalCount} tasks found</p>
                </div>

                <div className="task-toolbar">
                  <div className="search-box">
                    <Search size={17} />
                    <TaskSearch
                      key={search}
                      initialSearch={search}
                      onSearchChange={updateSearchUrl}
                    />
                  </div>

                  <select
                    aria-label="Filter by project"
                    className="project-select"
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
              </div>

              <div className="filter-tabs" aria-label="Task filters">
                {FILTERS.map((option) => (
                  <button
                    key={option}
                    className={filter === option ? "filter-tab active" : "filter-tab"}
                    onClick={() => updateUrl(option, 1)}
                    aria-pressed={filter === option}
                  >
                    {option}
                  </button>
                ))}
              </div>

              {isLoading && <TaskLoadingStatus />}

              {error && (
                <p className="error-message" role="alert">
                  {error.message}
                </p>
              )}

              {!isLoading && !error && tasks.length === 0 && (
                <div className="empty-state">
                  <div className="empty-icon">
                    <ListTodo size={28} />
                  </div>
                  <h3>
                    {filter === "All"
                      ? "Your workspace is clear"
                      : "No matching tasks"}
                  </h3>
                  <p>
                    {filter === "All"
                      ? "Create your first task above and start making progress."
                      : "Try changing your filters or search terms."}
                  </p>
                </div>
              )}

              {tasks.length > 0 && (
                <div className="task-list-content">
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
                </div>
              )}

              {totalPages > 0 && (
                <div className="pagination">
                  <span>
                    Page <strong>{page}</strong> of {totalPages}
                  </span>

                  <div className="pagination-actions">
                    <button
                      onClick={() => updateUrl(filter, page - 1)}
                      disabled={page <= 1}
                      aria-label="Previous page"
                    >
                      <ChevronLeft size={18} />
                    </button>

                    <button
                      onClick={() => updateUrl(filter, page + 1)}
                      disabled={page >= totalPages}
                      aria-label="Next page"
                    >
                      <ChevronRight size={18} />
                    </button>
                  </div>
                </div>
              )}
            </div>
          </section>
        </div>
      </main>
    </div>
  );
}

interface TaskSearchProps {
  initialSearch: string;
  onSearchChange: (search: string) => void;
}

function TaskSearch({
  initialSearch,
  onSearchChange,
}: TaskSearchProps) {
  const [searchInput, setSearchInput] = useState(initialSearch);

  useEffect(() => {
    const timeout = window.setTimeout(() => {
      onSearchChange(searchInput);
    }, 300);

    return () => window.clearTimeout(timeout);
  }, [searchInput, onSearchChange]);

  return (
    <input
      id="task-search"
      type="search"
      aria-label="Search tasks"
      value={searchInput}
      onChange={(e) => setSearchInput(e.target.value)}
      placeholder="Search tasks..."
    />
  );
}

function TaskLoadingStatus() {
  const [showColdStartMessage, setShowColdStartMessage] = useState(false);

  useEffect(() => {
    const timeout = window.setTimeout(() => {
      setShowColdStartMessage(true);
    }, 5000);

    return () => window.clearTimeout(timeout);
  }, []);

  return (
    <p className="loading-message" role="status">
      {showColdStartMessage
        ? "Waking up the server. This can take up to a minute..."
        : "Loading tasks..."}
    </p>
  );
}
