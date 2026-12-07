
import { z } from "zod";

const API_BASE_URL = import.meta.env.VITE_API_URL;

if (!API_BASE_URL) {
  throw new Error("VITE_API_URL is not configured.");
}

export class ApiError extends Error {
  status: number;
  problem: ProblemDetails | null;

  constructor(
    message: string,
    status: number,
    problem: ProblemDetails | null = null,
  ) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.problem = problem;
  }
}

interface ProblemDetails {
  title?: string;
  detail?: string;
  error?: string;
  errors?: Record<string, string[]>;
}

async function getProblemDetails(
  response: Response,
): Promise<ProblemDetails | null> {
  try {
    return (await response.json()) as ProblemDetails;
  } catch {
    return null;
  }
}

function getErrorMessage(
  problem: ProblemDetails | null,
  status: number,
): string {
  if (status === 429) {
    return "Too many attempts. Please try again in a minute.";
  }

  if (status >= 500) {
    return "Something went wrong on the server. Please try again.";
  }

  const validationMessage = problem?.errors
    ? Object.values(problem.errors).flat()[0]
    : undefined;

  return (
    problem?.error ??
    problem?.detail ??
    validationMessage ??
    problem?.title ??
    `Request failed (${status}). Please try again.`
  );
}

export async function apiRequest<T>(
  path: string,
  schema: z.ZodType<T>,
  options: RequestInit = {},
  token?: string,
): Promise<T> {
  const headers = new Headers(options.headers);

  headers.set("Accept", "application/json");

  if (options.body && !(options.body instanceof FormData)) {
    headers.set("Content-Type", "application/json");
  }

  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  let response: Response;

  try {
    response = await fetch(`${API_BASE_URL}${path}`, {
      ...options,
      headers,
    });
  } catch (error) {
    if (error instanceof Error && error.name === "AbortError") {
      throw error;
    }

    console.error("API network error:", error);

    throw new ApiError(
      "Unable to connect to the server. Check your connection and try again.",
      0,
    );
  }

  if (response.status === 204) {
    return schema.parse(undefined);
  }

  if (!response.ok) {
    const problem = await getProblemDetails(response);

    throw new ApiError(
      getErrorMessage(problem, response.status),
      response.status,
      problem,
    );
  }

  let data: unknown;

  try {
    data = await response.json();
  } catch (error) {
    console.error("Invalid JSON response:", error);
    throw new ApiError(
      "The server returned an invalid response. Please try again.",
      response.status,
    );
  }

  const result = schema.safeParse(data);

  if (!result.success) {
    console.error("API response validation failed:", result.error);

    throw new ApiError(
      "The server returned unexpected data. Please try again.",
      response.status,
    );
  }

  return result.data;
}
