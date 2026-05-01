import { useAuth } from '../auth/AuthContext'

export const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:7158'

export type TaskItemStatus = 'Todo' | 'InProgress' | 'Done'

export type TaskDto = {
  id: string
  title: string
  description: string
  status: TaskItemStatus
  dueDate: string | null
  createdAt: string
  updatedAt: string | null
}

export type UpsertTaskRequest = {
  title: string
  description: string
  status: TaskItemStatus
  dueDate: string | null
}

async function request<T>(
  path: string,
  options: RequestInit & { token?: string | null } = {},
): Promise<T> {
  const res = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...(options.token ? { Authorization: `Bearer ${options.token}` } : {}),
      ...(options.headers ?? {}),
    },
  })

  if (!res.ok) {
    const text = await res.text().catch(() => '')
    throw new Error(text || `HTTP ${res.status}`)
  }

  if (res.status === 204) return undefined as T
  return (await res.json()) as T
}

export async function login(email: string, password: string) {
  const data = await request<{ access_token: string }>('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify({ email, password }),
  })
  return data.access_token
}

export async function listTasks(token: string) {
  return await request<TaskDto[]>('/api/tasks', { token })
}

export async function createTask(token: string, payload: UpsertTaskRequest) {
  return await request<{ id: string }>('/api/tasks', {
    method: 'POST',
    token,
    body: JSON.stringify(payload),
  })
}

export async function updateTask(
  token: string,
  id: string,
  payload: UpsertTaskRequest,
) {
  await request<void>(`/api/tasks/${id}`, {
    method: 'PUT',
    token,
    body: JSON.stringify(payload),
  })
}

export async function deleteTask(token: string, id: string) {
  await request<void>(`/api/tasks/${id}`, { method: 'DELETE', token })
}

export function useApi() {
  const auth = useAuth()
  if (!auth.token) {
    throw new Error('No token: please sign in first')
  }

  return {
    token: auth.token,
    listTasks: () => listTasks(auth.token!),
    createTask: (payload: UpsertTaskRequest) => createTask(auth.token!, payload),
    updateTask: (id: string, payload: UpsertTaskRequest) =>
      updateTask(auth.token!, id, payload),
    deleteTask: (id: string) => deleteTask(auth.token!, id),
  }
}

