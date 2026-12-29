
import { useState } from "react";
import type { ChangeEvent, FormEvent } from "react";
import { Plus } from "lucide-react";

import type { Priority, Project } from "../types";

interface TaskFormProps {
  projects?: Project[];
  onAddTask: (
    title: string,
    priority: Priority,
    projectId?: number | null,
  ) => void;
}

const PRIORITIES: Priority[] = ["Low", "Medium", "High"];
const DEFAULT_PRIORITY: Priority = "Medium";

function isPriority(value: string): value is Priority {
  return PRIORITIES.includes(value as Priority);
}

export default function TaskForm({ projects = [], onAddTask }: TaskFormProps) {
  const [title, setTitle] = useState("");
  const [priority, setPriority] = useState<Priority>(DEFAULT_PRIORITY);
  const [projectId, setProjectId] = useState("");
  const [error, setError] = useState("");

  const handleSubmit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();

    const trimmedTitle = title.trim();

    if (!trimmedTitle) {
      setError("Task title is required.");
      return;
    }

    if (projectId) {
      onAddTask(trimmedTitle, priority, Number(projectId));
    } else {
      onAddTask(trimmedTitle, priority);
    }

    setTitle("");
    setPriority(DEFAULT_PRIORITY);
    setProjectId("");
    setError("");
  };

  return (
    <form className="task-form" onSubmit={handleSubmit} noValidate>
      <div className="task-form-field task-title-field">
        <label htmlFor="task-title">Task title</label>

        <input
          id="task-title"
          type="text"
          value={title}
          onChange={(e: ChangeEvent<HTMLInputElement>) => {
            setTitle(e.target.value);
            setError("");
          }}
          placeholder="What needs to get done?"
          maxLength={100}
          aria-invalid={Boolean(error)}
          aria-describedby={error ? "task-title-error" : undefined}
        />

        {error && (
          <p className="form-error" id="task-title-error" role="alert">
            {error}
          </p>
        )}
      </div>

      <div className="task-form-field">
        <label htmlFor="task-priority">Priority</label>

        <select
          id="task-priority"
          value={priority}
          onChange={(e: ChangeEvent<HTMLSelectElement>) => {
            if (isPriority(e.target.value)) {
              setPriority(e.target.value);
            }
          }}
        >
          {PRIORITIES.map((item) => (
            <option key={item} value={item}>
              {item}
            </option>
          ))}
        </select>
      </div>

      <div className="task-form-field">
        <label htmlFor="task-project">Project</label>

        <select
          id="task-project"
          value={projectId}
          onChange={(e) => setProjectId(e.target.value)}
        >
          <option value="">No project</option>

          {projects.map((project) => (
            <option key={project.id} value={project.id}>
              {project.name}
            </option>
          ))}
        </select>
      </div>

      <button className="add-task-button" type="submit">
        <Plus size={17} />
        Add Task
      </button>
    </form>
  );
}
