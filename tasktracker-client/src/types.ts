
import { z } from "zod";

export const prioritySchema = z.enum(["Low", "Medium", "High"]);

export const taskSchema = z.object({
  id: z.number().int().positive(),
  title: z.string().min(1).max(100),
  priority: prioritySchema,
  isDone: z.boolean(),
  projectId: z.number().int().positive().nullable().optional(),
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

export const projectSchema = z.object({
  id: z.number().int().positive(),
  name: z.string(),
  taskCount: z.number().int().nonnegative().optional(),
});

export type Project = z.infer<typeof projectSchema>;

export const projectsSchema = z.array(projectSchema);
