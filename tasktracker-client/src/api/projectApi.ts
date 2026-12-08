
import { apiRequest } from "./api";
import { projectSchema, projectsSchema } from "../types";

export function getProjects(token: string, signal?: AbortSignal) {
  return apiRequest(
    "/api/projects",
    projectsSchema,
    { method: "GET", signal },
    token,
  );
}

export function createProject(name: string, token: string) {
  return apiRequest(
    "/api/projects",
    projectSchema,
    {
      method: "POST",
      body: JSON.stringify({ name }),
    },
    token,
  );
}
