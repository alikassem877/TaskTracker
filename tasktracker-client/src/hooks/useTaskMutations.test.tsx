
import { render, screen, waitFor, act, fireEvent } from "@testing-library/react";
import { QueryClient, QueryClientProvider, useQuery } from "@tanstack/react-query";
import { describe, it, expect, vi } from "vitest";

import { useTaskMutations } from "./useTaskMutations";
import { completeTask } from "../api/taskApi";

import type { PagedTasks } from "../types";

vi.mock("../api/taskApi", () => ({
  createTask: vi.fn(),
  deleteTask: vi.fn(),
  completeTask: vi.fn(),
  reopenTask: vi.fn(),
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ token: "test-token" }),
}));

const queryKey = ["tasks", "test-token", 1, 10, "All"];

function TestComponent() {
  const { data } = useQuery<PagedTasks>({
    queryKey,
    queryFn: async () => {
      throw new Error("Query should not run in this test.");
    },
    enabled: false,
  });

  const { toggleTask } = useTaskMutations();

  return (
    <div>
      <p data-testid="task-status">
        {data?.items[0]?.isDone ? "Done" : "Active"}
      </p>

      <button
        onClick={() => toggleTask.mutate({ id: 1, isDone: false })}
      >
        Complete task
      </button>
    </div>
  );
}

describe("useTaskMutations optimistic rollback", () => {
  it("updates immediately and rolls back when the API fails", async () => {
    let rejectRequest!: (error: Error) => void;

    vi.mocked(completeTask).mockReturnValue(
      new Promise<void>((_resolve, reject) => {
        rejectRequest = reject;
      }),
    );

    const queryClient = new QueryClient({
      defaultOptions: {
        queries: { retry: false },
        mutations: { retry: false },
      },
    });

    queryClient.setQueryData<PagedTasks>(queryKey, {
      items: [
        {
          id: 1,
          title: "Test task",
          priority: "High",
          isDone: false,
        },
      ],
      page: 1,
      pageSize: 10,
      totalCount: 1,
    });

    render(
      <QueryClientProvider client={queryClient}>
        <TestComponent />
      </QueryClientProvider>,
    );

    expect(screen.getByTestId("task-status")).toHaveTextContent("Active");

    await act(async () => {
      fireEvent.click(
        screen.getByRole("button", { name: "Complete task" }),
      );
    });

    await waitFor(() => {
      expect(screen.getByTestId("task-status")).toHaveTextContent("Done");
    });

    await act(async () => {
      rejectRequest(new Error("Server error: 500"));
    });

    await waitFor(() => {
      expect(screen.getByTestId("task-status")).toHaveTextContent("Active");
    });

    queryClient.clear();
  });
});
