import { z } from 'zod';
import { apiRequest } from './api';

const authResponseSchema = z.object({
  id: z.number().int().positive(),
  email: z.string().email(),
  token: z.string().min(1),
});

const registerResponseSchema = z.object({
  id: z.number().int().positive(),
  email: z.string().email(),
});

export function loginUser(email: string, password: string) {
  return apiRequest(
    '/api/auth/login',
    authResponseSchema,
    {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }
  );
}

export function registerUser(email: string, password: string) {
  return apiRequest(
    '/api/auth/register',
    registerResponseSchema,
    {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }
  );
}