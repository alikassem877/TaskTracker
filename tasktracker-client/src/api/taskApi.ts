import { apiRequest } from './api';
import { pagedTasksSchema, taskSchema } from '../types';
import type { PagedTasks, Priority } from '../types';
import { z } from 'zod';

export interface TaskQuery {
  page?: number;
  pageSize?: number;
  isDone?: boolean;
  priority?: Priority;
  search?: string;
  projectId?: number;
}

export function getTasks(
  token: string,
  query: TaskQuery = {},
  signal?: AbortSignal
): Promise<PagedTasks> {
  const params = new URLSearchParams();

  if (query.page !== undefined) {
    params.set('page', String(query.page));
  }

  if (query.pageSize !== undefined) {
    params.set('pageSize', String(query.pageSize));
  }

  if (query.isDone !== undefined) {
    params.set('isDone', String(query.isDone));
  }

  if (query.priority) {
    params.set('priority', query.priority);
  }

  if (query.search) {
    params.set('search', query.search);
  }

  if (query.projectId !== undefined) {
  params.set("projectId", String(query.projectId));
 }

  const queryString = params.toString();

  return apiRequest(
    `/api/tasks${queryString ? `?${queryString}` : ''}`,
    pagedTasksSchema,
    { method: 'GET', signal },
    token
  );
}

export function createTask(
  title: string,
  priority: Priority,
  token: string,
  projectId?: number | null,
) {
  return apiRequest(
    "/api/tasks",
    taskSchema,
    {
      method: "POST",
      body: JSON.stringify({ title, priority, projectId }),
    },
    token,
  );
}

export function deleteTask(id: number, token: string): Promise<void> {
  return apiRequest(
    `/api/tasks/${id}`,
    z.undefined(),
    { method: 'DELETE' },
    token
  );
}

export function completeTask(id: number, token: string): Promise<void> {
  return apiRequest(
    `/api/tasks/${id}/complete`,
    z.undefined(),
    { method: 'PUT' },
    token
  );
}

export function reopenTask(id: number, token: string): Promise<void> {
  return apiRequest(
    `/api/tasks/${id}/reopen`,
    z.undefined(),
    { method: 'PUT' },
    token
  );
}