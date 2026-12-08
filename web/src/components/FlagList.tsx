import { formatMoney } from '../format'
import type { Flag } from '../types'

export default function FlagList({ flags }: { flags: Flag[] }) {
  if (flags.length === 0) {
    return (
      <div className="flags ok" role="status">
        <strong>All checks passed.</strong> The numbers on this document add up.
      </div>
    )
  }

  return (
    <ul className="flags" aria-label="Flags">
      {flags.map((flag, index) => (
        <li key={index} className={`flag ${flag.severity}`}>
          <span className="badge">{flag.severity === 'error' ? 'Error' : 'Warning'}</span>
          <div>
            <p className="flag-message">{flag.message}</p>
            {flag.expected !== null && (
              <p className="flag-numbers">
                Expected <strong>{formatMoney(flag.expected)}</strong>, found{' '}
                <strong>{formatMoney(flag.found)}</strong>, difference{' '}
                <strong>{formatMoney(flag.difference)}</strong>
              </p>
            )}
          </div>
        </li>
      ))}
    </ul>
  )
}
