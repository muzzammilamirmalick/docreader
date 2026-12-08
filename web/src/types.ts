// These match the C# records in the API, in camelCase.

export type DocumentType = 'invoice' | 'receipt' | 'bankStatement'

export interface LineItem {
  description: string
  quantity: number | null
  unitPrice: number | null
  amount: number
}

export interface InvoiceData {
  vendor: string
  date: string | null
  invoiceNumber: string | null
  lineItems: LineItem[]
  subtotal: number | null
  tax: number | null
  total: number | null
}

// Money in is positive, money out is negative.
export interface Transaction {
  date: string
  description: string
  amount: number
  category: string | null
}

export interface StatementData {
  bankName: string
  periodStart: string | null
  periodEnd: string | null
  openingBalance: number
  closingBalance: number
  transactions: Transaction[]
}

export interface DocumentData {
  type: DocumentType
  invoice: InvoiceData | null
  statement: StatementData | null
}

export interface Flag {
  check: string
  severity: 'error' | 'warning'
  message: string
  expected: number | null
  found: number | null
  difference: number | null
}

export interface DocumentDetail {
  id: number
  fileName: string
  contentType: string
  uploadedAt: string
  hasFile: boolean
  data: DocumentData
  flags: Flag[]
}

export interface DocumentSummary {
  id: number
  fileName: string
  type: DocumentType
  uploadedAt: string
  label: string
  documentDate: string | null
  total: number | null
  flagCount: number
  hasFile: boolean
}

export interface SpendingItem {
  category: string
  total: number
}

export interface HistoryFilters {
  search: string
  type: DocumentType | ''
  flaggedOnly: boolean
}
