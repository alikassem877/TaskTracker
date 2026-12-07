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

  const taskQueryKey = ["tasks", userId];

  const invalidateTasks = () =>
    queryClient.invalidateQueries({ queryKey: taskQueryKey });

  const addTask = useMutation({
    mutationFn: ({
      title,
      priority,
    }: {
      title: string;
      priority: Priority;
    }) => createTask(title, priority, token!),
    onSuccess: invalidateTasks,
  });

  const deleteTask = useMutation({
    mutationFn: (id: number) => deleteTaskRequest(id, token!),
    onSuccess: invalidateTasks,
  });

  const toggleTask = useMutation({
    mutationFn: async ({
      id,
      isDone,
    }: {
      id: number;
      isDone: boolean;
    }) =>
      isDone
        ? reopenTask(id, token!)
        : completeTask(id, token!),

    onMutate: async ({ id, isDone }) => {
      await queryClient.cancelQueries({
        queryKey: taskQueryKey,
      });

      const previousQueries = queryClient.getQueriesData<PagedTasks>({
        queryKey: taskQueryKey,
      });

      queryClient.setQueriesData<PagedTasks>(
        { queryKey: taskQueryKey },
        (old) =>
          old
            ? {
                ...old,
                items: old.items.map((task) =>
                  task.id === id ? { ...task, isDone: !isDone } : task,
                ),
              }
            : old,
      );

      return { previousQueries };
    },

    onError: (_error, _variables, context) => {
      context?.previousQueries.forEach(([key, data]) => {
        queryClient.setQueryData(key, data);
      });
    },

    onSettled: invalidateTasks,
  });

  return { addTask, deleteTask, toggleTask };
}