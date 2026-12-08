
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useAuth } from "../auth/AuthContext";
import { getTasks } from "../api/taskApi";

export type TaskFilter = "All" | "Active" | "Done";

interface TaskFilters {
  page: number;
  pageSize: number;
  filter: TaskFilter;
  projectId?: number;
  search?: string;
}

export function useTasks({
  page,
  pageSize,
  filter,
  projectId,
  search,
}: TaskFilters) {
  const { token, userId } = useAuth();

  return useQuery({
    queryKey: [
      "tasks",
      userId,
      page,
      pageSize,
      filter,
      projectId,
      search,
    ],
    queryFn: ({ signal }) =>
      getTasks(
        token!,
        {
          page,
          pageSize,
          projectId,
          search,
          isDone:
            filter === "Active"
              ? false
              : filter === "Done"
                ? true
                : undefined,
        },
        signal,
      ),
    enabled: Boolean(token && userId),
    placeholderData: keepPreviousData,
  });
}
