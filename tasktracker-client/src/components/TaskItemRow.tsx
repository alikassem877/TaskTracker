import { Check, RotateCcw, Trash2, Circle } from "lucide-react";
import type { TaskItem } from "../types";

interface TaskItemRowProps {
  task: TaskItem;
  onToggle: (id: number) => void;
  onDelete: (id: number) => void;
}

function TaskItemRow({ task, onToggle, onDelete }: TaskItemRowProps) {
  const priorityClass = task.priority.toLowerCase();

  return (
    <li className={`task-row ${task.isDone ? "completed" : ""}`}>
      <button
        className={`task-check ${task.isDone ? "checked" : ""}`}
        onClick={() => onToggle(task.id)}
        aria-label={task.isDone ? "Reopen task" : "Complete task"}
        title={task.isDone ? "Reopen task" : "Complete task"}
      >
        {task.isDone ? <Check size={15} /> : <Circle size={18} />}
      </button>

      <div className="task-row-content">
        <span className="task-row-title">{task.title}</span>
        <span className={`priority-badge ${priorityClass}`}>
          <span />
          {task.priority}
        </span>
      </div>

      <div className="task-row-actions">
        <button
          className="task-action-button"
          onClick={() => onToggle(task.id)}
          aria-label={task.isDone ? "Undo completion" : "Mark as complete"}
          title={task.isDone ? "Undo" : "Complete"}
        >
          {task.isDone ? <RotateCcw size={16} /> : <Check size={16} />}
        </button>

        <button
          className="task-action-button delete"
          onClick={() => onDelete(task.id)}
          aria-label="Delete task"
          title="Delete task"
        >
          <Trash2 size={16} />
        </button>
      </div>
    </li>
  );
}

export default TaskItemRow;
