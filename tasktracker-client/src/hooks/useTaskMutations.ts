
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

  const requireToken = (): string => {
    if (!token) {
      throw new Error("You must be logged in to modify tasks.");
    }

    return token;
  };

  const taskQueryKey = ["tasks", userId];

  const invalidateTasks = () =>
    queryClient.invalidateQueries({
      queryKey: taskQueryKey,
    });

    const addTask = useMutation({
  mutationFn: ({
    title,
    priority,
    projectId,
  }: {
    title: string;
    priority: Priority;
    projectId?: number | null;
  }) =>
    createTask(title, priority, requireToken(), projectId),

  onSuccess: invalidateTasks,
});

 const deleteTask = useMutation({
  mutationFn: (id: number) =>
    deleteTaskRequest(id, requireToken()),

  onMutate: async (id) => {
    await queryClient.cancelQueries({
      queryKey: taskQueryKey,
    });

    const previousQueries =
      queryClient.getQueriesData<PagedTasks>({
        queryKey: taskQueryKey,
      });

    previousQueries.forEach(([key, old]) => {
      if (!old) return;

      const taskExists = old.items.some(
        (task) => task.id === id,
      );

      if (!taskExists) return;

      queryClient.setQueryData<PagedTasks>(key, {
        ...old,
        items: old.items.filter((task) => task.id !== id),
        totalCount: Math.max(0, old.totalCount - 1),
      });
    });

    return { previousQueries };
  },

  onError: (_error, _id, context) => {
    context?.previousQueries.forEach(([key, data]) => {
      queryClient.setQueryData(key, data);
    });
  },

  onSettled: invalidateTasks,
});

  const toggleTask = useMutation({
    mutationFn: async ({
      id,
      isDone,
    }: {
      id: number;
      isDone: boolean;
    }) => {
      const authToken = requireToken();

      return isDone
        ? reopenTask(id, authToken)
        : completeTask(id, authToken);
    },

    onMutate: async ({ id, isDone }) => {
      await queryClient.cancelQueries({
        queryKey: taskQueryKey,
      });

      const previousQueries =
        queryClient.getQueriesData<PagedTasks>({
          queryKey: taskQueryKey,
        });

      previousQueries.forEach(([key, old]) => {
        if (!old) return;

        const filter = key[4];

        const taskExists = old.items.some(
          (task) => task.id === id,
        );

        const shouldRemove =
          (filter === "Active" && !isDone) ||
          (filter === "Done" && isDone);

        const updatedItems = old.items
          .map((task) =>
            task.id === id
              ? { ...task, isDone: !isDone }
              : task,
          )
          .filter((task) => {
            if (filter === "Active") return !task.isDone;
            if (filter === "Done") return task.isDone;
            return true;
          });

        queryClient.setQueryData<PagedTasks>(key, {
          ...old,
          items: updatedItems,
          totalCount:
            shouldRemove && taskExists
              ? Math.max(0, old.totalCount - 1)
              : old.totalCount,
        });
      });

      return { previousQueries };
    },

    onError: (_error, _variables, context) => {
      context?.previousQueries.forEach(([key, data]) => {
        queryClient.setQueryData(key, data);
      });
    },

    onSettled: invalidateTasks,
  });

  return {
    addTask,
    deleteTask,
    toggleTask,
  };
}
