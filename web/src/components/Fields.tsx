import { toNumberOrNull } from '../format'

// Small labelled inputs shared by the invoice and statement forms.

interface TextProps {
  label: string
  value: string | null
  onChange: (value: string) => void
  type?: 'text' | 'date'
}

export function TextField({ label, value, onChange, type = 'text' }: TextProps) {
  return (
    <label className="field">
      <span>{label}</span>
      <input type={type} value={value ?? ''} onChange={(e) => onChange(e.target.value)} />
    </label>
  )
}

interface NumberProps {
  label: string
  value: number | null
  onChange: (value: number | null) => void
}

export function NumberField({ label, value, onChange }: NumberProps) {
  return (
    <label className="field">
      <span>{label}</span>
      <input
        type="number"
        step="0.01"
        inputMode="decimal"
        value={value ?? ''}
        onChange={(e) => onChange(toNumberOrNull(e.target.value))}
      />
    </label>
  )
}

// A bare input for use inside table cells, labelled for screen readers.
export function CellInput({
  label,
  value,
  onChange,
  type = 'text',
}: {
  label: string
  value: string | number | null
  onChange: (value: string) => void
  type?: 'text' | 'number' | 'date'
}) {
  return (
    <input
      aria-label={label}
      type={type}
      step={type === 'number' ? '0.01' : undefined}
      value={value ?? ''}
      onChange={(e) => onChange(e.target.value)}
    />
  )
}
