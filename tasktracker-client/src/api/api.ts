import { z } from 'zod';

const API_BASE_URL = import.meta.env.VITE_API_URL;

if (!API_BASE_URL) {
  throw new Error('VITE_API_URL is not configured.');
}

export class ApiError extends Error {
  status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

interface ProblemDetails {
  title?: string;
  detail?: string;
  error?: string;
  errors?: Record<string, string[]>;
}

async function getErrorMessage(response: Response): Promise<string> {
  try {
    const problem: ProblemDetails = await response.json();

    const validationMessage = problem.errors
      ? Object.values(problem.errors).flat()[0]
      : undefined;

    return (
  problem.error ??
  problem.detail ??
  validationMessage ??
  problem.title ??
  `Request failed with status ${response.status}`
);
  } catch {
    return `Request failed with status ${response.status}`;
  }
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
    throw new ApiError(
      await getErrorMessage(response),
      response.status
    );
  }

  const data: unknown = await response.json();

  return schema.parse(data);
}