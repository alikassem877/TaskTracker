import { z } from 'zod';

export const prioritySchema = z.enum(['Low', 'Medium', 'High']);

export const taskSchema = z.object({
  id: z.number().int().positive(),
  title: z.string().min(1).max(100),
  priority: prioritySchema,
  isDone: z.boolean(),
});

export type Priority = z.infer<typeof prioritySchema>;
export type TaskItem = z.infer<typeof taskSchema>;

export const pagedTasksSchema = z.object({
  items: z.array(taskSchema),
  page: z.number().int().positive(),
  pageSize: z.number().int().positive(),
  totalCount: z.number().int().nonnegative(),
});

export type PagedTasks = z.infer<typeof pagedTasksSchema>;