import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { formatMoney } from '../format'
import type { SpendingItem } from '../types'

// One series, so one color and no legend. Bars run sideways so long category names stay readable.
export default function SpendingChart({ items }: { items: SpendingItem[] }) {
  const height = 60 + items.length * 40

  return (
    <div className="chart" style={{ height }}>
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={items} layout="vertical" margin={{ top: 8, right: 24, bottom: 8, left: 8 }}>
          <CartesianGrid horizontal={false} stroke="var(--grid)" />
          <XAxis
            type="number"
            tickFormatter={(value: number) => formatMoney(value).replace('.00', '')}
            tick={{ fill: 'var(--text-muted)', fontSize: 12 }}
            axisLine={false}
            tickLine={false}
          />
          <YAxis
            type="category"
            dataKey="category"
            width={110}
            tick={{ fill: 'var(--text)', fontSize: 13 }}
            axisLine={false}
            tickLine={false}
          />
          <Tooltip
            cursor={{ fill: 'var(--hover)' }}
            formatter={(value) => [formatMoney(Number(value)), 'Spent']}
            contentStyle={{ borderRadius: 8, border: '1px solid var(--border)', background: 'var(--surface)' }}
          />
          <Bar dataKey="total" fill="var(--chart)" radius={[0, 4, 4, 0]} barSize={22} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}
