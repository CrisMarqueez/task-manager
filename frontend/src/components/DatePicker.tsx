import { useEffect, useMemo, useRef, useState } from 'react'

type Props = {
  value: string // yyyy-mm-dd or ''
  onChange: (next: string) => void
  placeholder?: string
}

function parseYmd(value: string): Date | null {
  if (!value) return null
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value)
  if (!m) return null
  const y = Number(m[1])
  const mo = Number(m[2]) - 1
  const d = Number(m[3])
  const date = new Date(Date.UTC(y, mo, d))
  if (Number.isNaN(date.getTime())) return null
  return date
}

function toYmd(date: Date): string {
  const y = date.getUTCFullYear()
  const m = String(date.getUTCMonth() + 1).padStart(2, '0')
  const d = String(date.getUTCDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

function monthLabel(d: Date): string {
  return d.toLocaleString(undefined, { month: 'long', year: 'numeric' })
}

function startOfMonthUTC(d: Date): Date {
  return new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), 1))
}

function addMonthsUTC(d: Date, months: number): Date {
  return new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + months, 1))
}

function daysInMonthUTC(d: Date): number {
  return new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + 1, 0)).getUTCDate()
}

// Monday-first index: Mon=0..Sun=6
function weekdayIndexMondayFirstUTC(d: Date): number {
  const day = d.getUTCDay() // Sun=0..Sat=6
  return (day + 6) % 7
}

export function DatePicker({ value, onChange, placeholder }: Props) {
  const selected = useMemo(() => parseYmd(value), [value])
  const [open, setOpen] = useState(false)
  const [view, setView] = useState<Date>(() =>
    startOfMonthUTC(selected ?? new Date()),
  )

  const rootRef = useRef<HTMLDivElement | null>(null)

  useEffect(() => {
    if (selected) setView(startOfMonthUTC(selected))
  }, [selected])

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  useEffect(() => {
    const onDocMouseDown = (e: MouseEvent) => {
      if (!open) return
      const el = rootRef.current
      if (!el) return
      if (e.target instanceof Node && !el.contains(e.target)) setOpen(false)
    }
    document.addEventListener('mousedown', onDocMouseDown)
    return () => document.removeEventListener('mousedown', onDocMouseDown)
  }, [open])

  const monthStart = startOfMonthUTC(view)
  const offset = weekdayIndexMondayFirstUTC(monthStart)
  const days = daysInMonthUTC(monthStart)

  const grid: Array<{ date: Date; inMonth: boolean }> = []

  // previous month filler
  const prevMonth = addMonthsUTC(monthStart, -1)
  const prevDays = daysInMonthUTC(prevMonth)
  for (let i = 0; i < offset; i++) {
    const day = prevDays - offset + i + 1
    grid.push({ date: new Date(Date.UTC(prevMonth.getUTCFullYear(), prevMonth.getUTCMonth(), day)), inMonth: false })
  }

  // current month
  for (let day = 1; day <= days; day++) {
    grid.push({ date: new Date(Date.UTC(monthStart.getUTCFullYear(), monthStart.getUTCMonth(), day)), inMonth: true })
  }

  // next month filler to complete 6 rows
  const nextMonth = addMonthsUTC(monthStart, 1)
  while (grid.length % 7 !== 0) {
    const day = grid.length - (offset + days) + 1
    grid.push({ date: new Date(Date.UTC(nextMonth.getUTCFullYear(), nextMonth.getUTCMonth(), day)), inMonth: false })
  }
  while (grid.length < 42) {
    const day = grid.length - (offset + days) + 1
    grid.push({ date: new Date(Date.UTC(nextMonth.getUTCFullYear(), nextMonth.getUTCMonth(), day)), inMonth: false })
  }

  const selectedYmd = selected ? toYmd(selected) : ''

  return (
    <div className="dateField" ref={rootRef}>
      <button
        type="button"
        className="dateInput"
        onClick={() => setOpen((v) => !v)}
        aria-haspopup="dialog"
        aria-expanded={open}
      >
        <span className={value ? 'dateValue' : 'datePlaceholder'}>
          {value || placeholder || 'Select date'}
        </span>
        <span className="dateIcon" aria-hidden="true">
          📅
        </span>
      </button>

      {open ? (
        <div className="calendarPopover" role="dialog" aria-label="Calendar">
          <div className="calendarHeader">
            <button
              type="button"
              className="calendarNavBtn"
              onClick={() => setView((d) => addMonthsUTC(d, -1))}
              aria-label="Previous month"
            >
              ‹
            </button>
            <div className="calendarTitle">{monthLabel(monthStart)}</div>
            <button
              type="button"
              className="calendarNavBtn"
              onClick={() => setView((d) => addMonthsUTC(d, 1))}
              aria-label="Next month"
            >
              ›
            </button>
          </div>

          <div className="calendarGrid">
            {['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'].map((d) => (
              <div key={d} className="calendarDow">
                {d}
              </div>
            ))}

            {grid.map(({ date, inMonth }, idx) => {
              const ymd = toYmd(date)
              const isSelected = ymd === selectedYmd
              return (
                <button
                  key={`${ymd}-${idx}`}
                  type="button"
                  className={[
                    'calendarDay',
                    inMonth ? '' : 'calendarDayMuted',
                    isSelected ? 'calendarDaySelected' : '',
                  ].join(' ')}
                  onClick={() => {
                    onChange(ymd)
                    setOpen(false)
                  }}
                >
                  {date.getUTCDate()}
                </button>
              )
            })}
          </div>

          <div className="calendarFooter">
            <button
              type="button"
              className="button"
              onClick={() => {
                onChange('')
                setOpen(false)
              }}
              disabled={!value}
            >
              Clear
            </button>
            <button
              type="button"
              className="button buttonPrimary"
              onClick={() => {
                const today = new Date()
                const todayUTC = new Date(Date.UTC(today.getFullYear(), today.getMonth(), today.getDate()))
                onChange(toYmd(todayUTC))
                setOpen(false)
              }}
            >
              Today
            </button>
          </div>
        </div>
      ) : null}
    </div>
  )
}

