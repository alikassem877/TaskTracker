
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, it, expect, vi } from "vitest";

import TaskForm from "./TaskForm";

describe("TaskForm", () => {
  it("shows an error when submitting an empty title", async () => {
    const user = userEvent.setup();
    const onAddTask = vi.fn();

    render(<TaskForm onAddTask={onAddTask} />);

    await user.click(screen.getByRole("button", { name: /add task/i }));

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Task title is required.",
    );

    expect(onAddTask).not.toHaveBeenCalled();
  });

  it("submits a valid task and clears the form", async () => {
    const user = userEvent.setup();
    const onAddTask = vi.fn();

    render(<TaskForm onAddTask={onAddTask} />);

    await user.type(screen.getByLabelText(/task title/i), "  Learn React  ");

    await user.selectOptions(
      screen.getByLabelText(/priority/i),
      "High",
    );

    await user.click(screen.getByRole("button", { name: /add task/i }));

    expect(onAddTask).toHaveBeenCalledWith("Learn React", "High");
    expect(screen.getByLabelText(/task title/i)).toHaveValue("");
  });
});
