import { useMutation, useQueryClient } from "@tanstack/react-query";

import {
  createTask,
  deleteTask as deleteTaskRequest,
  completeTask,
  reopenTask,
} from "../api/taskApi";

import { useAuth } from "../auth/AuthContext";
import type { Priority, PagedTasks } from "../types";

export function useTaskMutations() {
  const { token, userId } = useAuth();
  const queryClient = useQueryClient();

  // Ensure the user is authenticated before making API requests.
  const requireToken = (): string => {
    if (!token) {
      throw new Error("You must be logged in to modify tasks.");
    }

    return token;
  };

  // Shared query key for all task queries belonging to this user.
  const taskQueryKey = ["tasks", userId];

  const invalidateTasks = () =>
    queryClient.invalidateQueries({
      queryKey: taskQueryKey,
    });

  // Create a task.
  const addTask = useMutation({
    mutationFn: ({ title, priority }: { title: string; priority: Priority }) =>
      createTask(title, priority, requireToken()),

    onSuccess: invalidateTasks,
  });

  // Delete a task.
  const deleteTask = useMutation({
    mutationFn: (id: number) => deleteTaskRequest(id, requireToken()),

    onSuccess: invalidateTasks,
  });

  // Complete or reopen a task with an optimistic update.
  const toggleTask = useMutation({
    mutationFn: async ({ id, isDone }: { id: number; isDone: boolean }) => {
      const authToken = requireToken();

      return isDone ? reopenTask(id, authToken) : completeTask(id, authToken);
    },

    onMutate: async ({ id, isDone }) => {
      // Cancel in-flight requests to prevent stale data overwriting the update.
      await queryClient.cancelQueries({
        queryKey: taskQueryKey,
      });

      // Save the previous cached data for rollback.
      const previousQueries = queryClient.getQueriesData<PagedTasks>({
        queryKey: taskQueryKey,
      });

      // Update the task immediately in the cache.
      previousQueries.forEach(([key, old]) => {
        if (!old) return;

        const filter = key[4];

        const updatedItems = old.items
          .map((task) => (task.id === id ? { ...task, isDone: !isDone } : task))
          .filter((task) => {
            if (filter === "Active") return !task.isDone;
            if (filter === "Done") return task.isDone;

            return true;
          });

        queryClient.setQueryData<PagedTasks>(key, {
          ...old,
          items: updatedItems,
        });
      });

      return { previousQueries };
    },

    // Restore the previous cache if the API request fails.
    onError: (_error, _variables, context) => {
      context?.previousQueries.forEach(([key, data]) => {
        queryClient.setQueryData(key, data);
      });
    },

    // Refresh task data after success or failure.
    onSettled: invalidateTasks,
  });

  return {
    addTask,
    deleteTask,
    toggleTask,
  };
}
