import {
  render,
  screen,
  waitFor,
  act,
  fireEvent,
} from "@testing-library/react";
import {
  QueryClient,
  QueryClientProvider,
  useQuery,
} from "@tanstack/react-query";
import { describe, it, expect, vi } from "vitest";

import { useTaskMutations } from "./useTaskMutations";

import type { PagedTasks } from "../types";

import { completeTask, deleteTask as deleteTaskRequest } from "../api/taskApi";

vi.mock("../api/taskApi", () => ({
  createTask: vi.fn(),
  deleteTask: vi.fn(),
  completeTask: vi.fn(),
  reopenTask: vi.fn(),
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ token: "test-token", userId: 1 }),
}));

const queryKey = ["tasks", 1, 1, 10, "All"];

function TestComponent() {
  const { data } = useQuery<PagedTasks>({
    queryKey,
    queryFn: async () => {
      throw new Error("Query should not run in this test.");
    },
    enabled: false,
  });

  const { toggleTask, deleteTask } = useTaskMutations();

  return (
    <div>
      <p data-testid="task-status">
        {data?.items[0]?.isDone ? "Done" : "Active"}
      </p>

      <p data-testid="task-count">{data?.totalCount ?? 0}</p>

      <p data-testid="task-title">{data?.items[0]?.title ?? "No tasks"}</p>

      <button onClick={() => deleteTask.mutate(1)}>Delete task</button>

      <button onClick={() => toggleTask.mutate({ id: 1, isDone: false })}>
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
      fireEvent.click(screen.getByRole("button", { name: "Complete task" }));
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

it("removes a task immediately and restores it when deletion fails", async () => {
  let rejectRequest!: (error: Error) => void;

  vi.mocked(deleteTaskRequest).mockReturnValue(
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

  expect(screen.getByTestId("task-count")).toHaveTextContent("1");

  await act(async () => {
    fireEvent.click(
      screen.getByRole("button", { name: "Delete task" }),
    );
  });

  await waitFor(() => {
  expect(screen.getByTestId("task-count")).toHaveTextContent("0");
  expect(screen.getByTestId("task-title")).toHaveTextContent("No tasks");
});

  await act(async () => {
    rejectRequest(new Error("Server error: 500"));
  });

  await waitFor(() => {
    expect(screen.getByTestId("task-count")).toHaveTextContent("1");
    expect(screen.getByTestId("task-title")).toHaveTextContent("Test task");
  });

  queryClient.clear();
});