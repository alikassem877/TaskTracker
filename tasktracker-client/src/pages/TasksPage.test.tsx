import {
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, it, expect, vi } from "vitest";
import { MemoryRouter, useLocation } from "react-router";

import TasksPage from "./TasksPage";
import { useTasks } from "../hooks/useTasks";

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ logout: vi.fn() }),
}));

vi.mock("../hooks/useTasks", () => ({
  useTasks: vi.fn(() => ({
    data: { items: [], totalCount: 0 },
    isLoading: false,
    isFetching: false,
    error: null,
  })),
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

afterEach(() => {
  vi.useRealTimers();
  vi.clearAllMocks();
});

function LocationProbe() {
  const location = useLocation();

  return (
    <output data-testid="current-search">
      {location.search}
    </output>
  );
}

describe("TasksPage filters", () => {
  it("updates aria-pressed when selecting a filter", async () => {
    const user = userEvent.setup();

    render(
      <MemoryRouter>
        <TasksPage />
      </MemoryRouter>,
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

describe("TasksPage URL validation", () => {
  it.each(["abc", "-5", "999999"])(
    "falls back to page 1 for invalid page=%s",
    async (page) => {
      render(
        <MemoryRouter
          initialEntries={[
            `/?page=${page}&filter=hacked&projectId=-3`,
          ]}
        >
          <TasksPage />
        </MemoryRouter>,
      );

      await waitFor(() => {
        expect(useTasks).toHaveBeenCalledWith(
          expect.objectContaining({
            page: 1,
            filter: "All",
            projectId: undefined,
          }),
        );
      });

      expect(
        screen.getByRole("button", { name: "All" }),
      ).toHaveAttribute("aria-pressed", "true");
    },
  );
});

describe("TasksPage search debounce", () => {
  it("updates the search query once after typing stops", async () => {
    render(
      <MemoryRouter>
        <TasksPage />
        <LocationProbe />
      </MemoryRouter>,
    );

    const searchInput = screen.getByLabelText("Search tasks");

    fireEvent.change(searchInput, {
      target: { value: "react" },
    });

    // URL should not update immediately.
    expect(screen.getByTestId("current-search")).toHaveTextContent("");

    // Wait for the 300ms debounce and URL update.
    await waitFor(
      () => {
        expect(screen.getByTestId("current-search")).toHaveTextContent(
          "search=react",
        );
      },
      { timeout: 2000 },
    );

    const searchCalls = vi.mocked(useTasks).mock.calls.filter(
      ([args]) => args.search === "react",
    );

    expect(searchCalls).toHaveLength(1);
  });
});