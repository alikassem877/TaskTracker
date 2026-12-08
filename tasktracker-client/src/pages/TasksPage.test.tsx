
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, it, expect, vi } from "vitest";
import { MemoryRouter } from "react-router";

import TasksPage from "./TasksPage";

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ logout: vi.fn() }),
}));

vi.mock("../hooks/useTasks", () => ({
  useTasks: () => ({
    data: { items: [], totalCount: 0 },
    isLoading: false,
    isFetching: false,
    error: null,
  }),
}));

vi.mock("../hooks/useTaskMutations", () => ({
  useTaskMutations: () => ({
    addTask: { mutate: vi.fn(), error: null },
    deleteTask: { mutate: vi.fn(), error: null },
    toggleTask: { mutate: vi.fn(), error: null },
  }),
}));

vi.mock("../hooks/useProjects", () => ({
  useProjects: () => ({
    data: [],
  }),
}));

describe("TasksPage filters", () => {
  it("updates aria-pressed when selecting a filter", async () => {
    const user = userEvent.setup();

    render(
      <MemoryRouter>
        <TasksPage />
      </MemoryRouter>
    );

    const allButton = screen.getByRole("button", { name: "All" });
    const activeButton = screen.getByRole("button", { name: "Active" });
    const doneButton = screen.getByRole("button", { name: "Done" });

    expect(allButton).toHaveAttribute("aria-pressed", "true");
    expect(activeButton).toHaveAttribute("aria-pressed", "false");

    await user.click(activeButton);

    expect(activeButton).toHaveAttribute("aria-pressed", "true");
    expect(allButton).toHaveAttribute("aria-pressed", "false");

    await user.click(doneButton);

    expect(doneButton).toHaveAttribute("aria-pressed", "true");
    expect(activeButton).toHaveAttribute("aria-pressed", "false");
  });
});
