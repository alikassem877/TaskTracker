import { z } from 'zod';

const API_BASE_URL = import.meta.env.VITE_API_URL;

if (!API_BASE_URL) {
  throw new Error('VITE_API_URL is not configured.');
}

export class ApiError extends Error {
  status: number;
  problem: ProblemDetails | null;

  constructor(
    message: string,
    status: number,
    problem: ProblemDetails | null = null
  ) {
    super(message);
    this.name = 'ApiError';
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
  response: Response
): Promise<ProblemDetails | null> {
  try {
    return await response.json() as ProblemDetails;
  } catch {
    return null;
  }
}

function getErrorMessage(
  problem: ProblemDetails | null,
  status: number
): string {
  const validationMessage = problem?.errors
    ? Object.values(problem.errors).flat()[0]
    : undefined;

  return (
    problem?.error ??
    problem?.detail ??
    validationMessage ??
    problem?.title ??
    `Request failed with status ${status}`
  );
}

export async function apiRequest<T>(
  path: string,
  schema: z.ZodType<T>,
  options: RequestInit = {},
  token?: string
): Promise<T> {
  const headers = new Headers(options.headers);

  headers.set('Accept', 'application/json');

  if (options.body && !(options.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers,
  });

  if (response.status === 204) {
    return undefined as T;
  }

  if (!response.ok) {
  const problem = await getProblemDetails(response);

  throw new ApiError(
    getErrorMessage(problem, response.status),
    response.status,
    problem
  );
}

  const data: unknown = await response.json();

  return schema.parse(data);
}