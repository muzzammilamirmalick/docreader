import type { DocumentType } from './types'

const money = new Intl.NumberFormat('en-CA', { style: 'currency', currency: 'CAD' })

export function formatMoney(value: number | null | undefined): string {
  return value === null || value === undefined ? '-' : money.format(value)
}

export function formatDate(value: string | null | undefined): string {
  return value ? value.slice(0, 10) : '-'
}

export const typeLabels: Record<DocumentType, string> = {
  invoice: 'Invoice',
  receipt: 'Receipt',
  bankStatement: 'Bank statement',
}

// Empty input means "no value", which is different from zero on a financial document.
export function toNumberOrNull(text: string): number | null {
  if (text.trim() === '') return null
  const value = Number(text)
  return Number.isNaN(value) ? null : value
}
