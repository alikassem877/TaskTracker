
import type { TaskFilter } from "../hooks/useTasks";

export const MAX_TASK_PAGE = 10_000;

const FILTERS: TaskFilter[] = ["All", "Active", "Done"];

export function parseTaskPage(value: string | null): number {
  if (!value || !/^\d+$/.test(value)) {
    return 1;
  }

  const page = Number(value);

  if (
    !Number.isSafeInteger(page) ||
    page < 1 ||
    page > MAX_TASK_PAGE
  ) {
    return 1;
  }

  return page;
}

export function parseTaskFilter(value: string | null): TaskFilter {
  return FILTERS.includes(value as TaskFilter)
    ? (value as TaskFilter)
    : "All";
}

export function parseProjectId(value: string | null): number | undefined {
  if (!value || !/^\d+$/.test(value)) {
    return undefined;
  }

  const projectId = Number(value);

  return Number.isSafeInteger(projectId) && projectId > 0
    ? projectId
    : undefined;
}
