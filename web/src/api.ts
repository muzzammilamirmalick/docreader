import type {
  DocumentData,
  DocumentDetail,
  DocumentSummary,
  HistoryFilters,
  SpendingItem,
} from './types'

export class ApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.status = status
  }
}

// Turns an error response into one readable sentence.
async function readError(response: Response): Promise<string> {
  try {
    const body = await response.json()
    if (body.errors) return Object.values(body.errors).flat().join(' ')
    if (body.detail && body.detail !== 'Failed') return body.detail
  } catch {
    // Not JSON, fall through to the generic message.
  }

  if (response.status === 429) return 'Too many requests. Please wait a minute and try again.'
  return `Something went wrong (error ${response.status}).`
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const response = await fetch(path, { credentials: 'same-origin', ...options })
  if (!response.ok) throw new ApiError(await readError(response), response.status)

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

function sendJson(method: string, body: unknown): RequestInit {
  return { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }
}

export function historyQuery(filters: HistoryFilters): string {
  const params = new URLSearchParams()
  if (filters.search) params.set('search', filters.search)
  if (filters.type) params.set('type', filters.type)
  if (filters.flaggedOnly) params.set('flaggedOnly', 'true')
  return params.toString()
}

export const api = {
  me: () => request<{ email: string; isDemo: boolean }>('/api/auth/me'),

  startDemo: () => request<{ email: string; isDemo: boolean }>('/api/demo/start', { method: 'POST' }),

  listSamples: () => request<{ fileName: string; description: string }[]>('/api/demo/samples'),

  // Downloads a sample so it can be uploaded exactly like a file from the visitor's computer.
  fetchSample: async (fileName: string) => {
    const response = await fetch(`/api/demo/samples/${encodeURIComponent(fileName)}`)
    if (!response.ok) throw new ApiError('Could not load the sample file.', response.status)
    const blob = await response.blob()
    return new File([blob], fileName, { type: blob.type })
  },

  login: (email: string, password: string) =>
    request<void>('/api/auth/login?useCookies=true', sendJson('POST', { email, password })),

  register: (email: string, password: string) =>
    request<void>('/api/auth/register', sendJson('POST', { email, password })),

  logout: () => request<void>('/api/auth/logout', { method: 'POST' }),

  uploadDocument: (file: File, keepFile: boolean) => {
    const form = new FormData()
    form.append('file', file)
    form.append('keepFile', String(keepFile))
    return request<DocumentDetail>('/api/documents', { method: 'POST', body: form })
  },

  listDocuments: (filters: HistoryFilters) =>
    request<DocumentSummary[]>(`/api/documents?${historyQuery(filters)}`),

  getDocument: (id: number) => request<DocumentDetail>(`/api/documents/${id}`),

  updateData: (id: number, data: DocumentData) =>
    request<DocumentDetail>(`/api/documents/${id}/data`, sendJson('PUT', data)),

  deleteDocument: (id: number) => request<void>(`/api/documents/${id}`, { method: 'DELETE' }),

  getSpending: (documentId?: number) =>
    request<SpendingItem[]>(documentId ? `/api/spending?documentId=${documentId}` : '/api/spending'),

  getSettings: () => request<{ transactionLimit: number }>('/api/settings'),

  saveSettings: (transactionLimit: number) =>
    request<{ transactionLimit: number }>('/api/settings', sendJson('PUT', { transactionLimit })),
}
