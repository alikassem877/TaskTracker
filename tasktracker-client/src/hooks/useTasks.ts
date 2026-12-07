
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useAuth } from "../auth/AuthContext";
import { getTasks } from "../api/taskApi";

export type TaskFilter = "All" | "Active" | "Done";

interface TaskFilters {
  page: number;
  pageSize: number;
  filter: TaskFilter;
}

export function useTasks({ page, pageSize, filter }: TaskFilters) {
  const { token } = useAuth();

  return useQuery({
    queryKey: ["tasks", token, page, pageSize, filter],
    queryFn: ({ signal }) =>
      getTasks(
        token!,
        {
          page,
          pageSize,
          isDone:
            filter === "Active"
              ? false
              : filter === "Done"
                ? true
                : undefined,
        },
        signal,
      ),
    enabled: Boolean(token),
    placeholderData: keepPreviousData,
  });
}
