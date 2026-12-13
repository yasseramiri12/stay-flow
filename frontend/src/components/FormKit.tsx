import {
  Children,
  forwardRef,
  isValidElement,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type ChangeEvent,
  type InputHTMLAttributes,
  type ReactElement,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes
} from 'react'
import { CalendarDays, Check, ChevronDown, ChevronLeft, ChevronRight, LoaderCircle } from 'lucide-react'
import { frDateToIso, isoToFrDate, toIsoDate } from '../lib/format'

export function FormCard({
  title,
  subtitle,
  children,
  className = ''
}: {
  title?: string
  subtitle?: string
  children: ReactNode
  className?: string
}) {
  return (
    <section className={`panel form-card ${className}`}>
      {(title || subtitle) && (
        <div className="panel-heading">
          <div>
            {title && <h2>{title}</h2>}
            {subtitle && <p>{subtitle}</p>}
          </div>
        </div>
      )}
      <div className="form-card-body">{children}</div>
    </section>
  )
}

export function FormGrid({
  columns = 2,
  children,
  className = ''
}: {
  columns?: 1 | 2 | 3
  children: ReactNode
  className?: string
}) {
  return <div className={`form-kit-grid form-kit-cols-${columns} ${className}`}>{children}</div>
}

export function FormField({
  label,
  htmlFor,
  required = false,
  error,
  hint,
  children
}: {
  label: string
  htmlFor?: string
  required?: boolean
  error?: string
  hint?: string
  children: ReactNode
}) {
  const autoId = useId()
  const errId = `${htmlFor ?? autoId}-err`
  return (
    <div className="form-field">
      <label className="form-label" htmlFor={htmlFor}>
        {label}
        {required && <span className="form-required" aria-hidden="true"> *</span>}
      </label>
      {children}
      {error ? (
        <small id={errId} role="alert" className="form-error">
          {error}
        </small>
      ) : (
        hint && <small className="form-hint">{hint}</small>
      )}
    </div>
  )
}

export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement> & { hasError?: boolean }>(
  ({ className = '', hasError, ...props }, ref) => (
    <input
      ref={ref}
      aria-invalid={hasError ? true : undefined}
      className={`form-control ${hasError ? 'form-control-error' : ''} ${className}`}
      {...props}
    />
  )
)
Input.displayName = 'Input'

export const NumberInput = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement> & { hasError?: boolean }>(
  ({ className = '', hasError, ...props }, ref) => (
    <input
      ref={ref}
      type="number"
      aria-invalid={hasError ? true : undefined}
      className={`form-control ${hasError ? 'form-control-error' : ''} ${className}`}
      {...props}
    />
  )
)
NumberInput.displayName = 'NumberInput'

interface ParsedOption {
  value: string
  label: string
  disabled: boolean
}

function extractOptions(children: ReactNode): ParsedOption[] {
  const list: ParsedOption[] = []
  Children.forEach(children, child => {
    if (!isValidElement(child)) return
    if (child.type === 'option') {
      const el = child as ReactElement<{ value?: string | number; disabled?: boolean; children?: ReactNode }>
      const rawChildren = Children.toArray(el.props.children)
        .map(c => (typeof c === 'string' || typeof c === 'number' ? String(c) : ''))
        .join('')
      const val = el.props.value !== undefined ? String(el.props.value) : rawChildren
      list.push({
        value: val,
        label: rawChildren || val,
        disabled: Boolean(el.props.disabled)
      })
    }
  })
  return list
}

export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement> & { hasError?: boolean }>(
  ({ className = '', hasError, children, id, name, value, defaultValue, disabled, onChange, onBlur, 'aria-label': ariaLabel, ...props }, ref) => {
    const options = useMemo(() => extractOptions(children), [children])
    const isControlled = value !== undefined
    const [open, setOpen] = useState(false)
    const [internalVal, setInternalVal] = useState<string>(() => {
      if (defaultValue !== undefined) return String(defaultValue)
      return options[0]?.value ?? ''
    })
    const [activeIdx, setActiveIdx] = useState(-1)
    const wrapRef = useRef<HTMLDivElement>(null)
    const nativeRef = useRef<HTMLSelectElement | null>(null)
    const listboxId = useId()

    const setCombinedRef = (node: HTMLSelectElement | null) => {
      nativeRef.current = node
      if (typeof ref === 'function') ref(node)
      else if (ref) ref.current = node
    }

    // Sync uncontrolled value when react-hook-form calls setValue/reset or options arrive
    useEffect(() => {
      if (isControlled) return
      const domVal = nativeRef.current?.value
      if (domVal !== undefined && domVal !== internalVal) {
        setInternalVal(domVal)
      }
    })

    const currentValue = isControlled ? String(value) : internalVal
    const selectedOption = options.find(o => o.value === currentValue) ?? options[0]

    useEffect(() => {
      if (!open) return
      const idx = options.findIndex(o => o.value === currentValue)
      setActiveIdx(idx >= 0 ? idx : 0)

      const onDocClick = (e: MouseEvent) => {
        if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
          setOpen(false)
        }
      }
      const onKey = (e: KeyboardEvent) => {
        if (e.key === 'Escape') {
          setOpen(false)
        }
      }
      document.addEventListener('mousedown', onDocClick)
      document.addEventListener('keydown', onKey)
      return () => {
        document.removeEventListener('mousedown', onDocClick)
        document.removeEventListener('keydown', onKey)
      }
    }, [open, currentValue, options])

    const selectValue = (nextVal: string) => {
      if (!isControlled) setInternalVal(nextVal)
      const el = nativeRef.current
      if (el) {
        const setter = Object.getOwnPropertyDescriptor(HTMLSelectElement.prototype, 'value')?.set
        setter?.call(el, nextVal)
        el.dispatchEvent(new Event('change', { bubbles: true }))
        if (onChange) {
          const synthetic = {
            target: el,
            currentTarget: el
          } as unknown as ChangeEvent<HTMLSelectElement>
          onChange(synthetic)
        }
      }
      setOpen(false)
    }

    const handleTriggerKeyDown = (e: React.KeyboardEvent<HTMLButtonElement>) => {
      if (disabled) return
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
        e.preventDefault()
        if (!open) {
          setOpen(true)
          return
        }
        const dir = e.key === 'ArrowDown' ? 1 : -1
        let next = activeIdx
        for (let i = 0; i < options.length; i++) {
          next = (next + dir + options.length) % options.length
          if (!options[next].disabled) {
            setActiveIdx(next)
            break
          }
        }
      } else if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault()
        if (open && activeIdx >= 0 && options[activeIdx] && !options[activeIdx].disabled) {
          selectValue(options[activeIdx].value)
        } else {
          setOpen(o => !o)
        }
      }
    }

    return (
      <div className={`sf-select-wrap ${open ? 'sf-select-open' : ''}`} ref={wrapRef}>
        <select
          ref={setCombinedRef}
          name={name}
          value={isControlled ? value : undefined}
          defaultValue={!isControlled ? defaultValue : undefined}
          disabled={disabled}
          onChange={e => {
            if (!isControlled) setInternalVal(e.target.value)
            onChange?.(e)
          }}
          onBlur={onBlur}
          tabIndex={-1}
          aria-hidden="true"
          className="sf-select-native"
          {...props}
        >
          {children}
        </select>

        <button
          id={id}
          type="button"
          role="combobox"
          aria-haspopup="listbox"
          aria-expanded={open}
          aria-controls={listboxId}
          aria-label={ariaLabel}
          aria-invalid={hasError ? true : undefined}
          disabled={disabled}
          onClick={() => !disabled && setOpen(o => !o)}
          onKeyDown={handleTriggerKeyDown}
          onBlur={() => {
            if (!open && onBlur && nativeRef.current) {
              onBlur({ target: nativeRef.current, currentTarget: nativeRef.current } as React.FocusEvent<HTMLSelectElement>)
            }
          }}
          className={`form-control sf-select-trigger ${hasError ? 'form-control-error' : ''} ${className}`}
        >
          <span className="sf-select-value">{selectedOption?.label ?? 'Sélectionner...'}</span>
          <ChevronDown size={16} className={`sf-select-chevron ${open ? 'rotated' : ''}`} aria-hidden="true" />
        </button>

        {open && (
          <div id={listboxId} role="listbox" className="sf-select-menu">
            {options.length === 0 ? (
              <div className="sf-select-empty">Aucune option</div>
            ) : (
              options.map((opt, idx) => {
                const isSelected = opt.value === currentValue
                const isActive = idx === activeIdx
                return (
                  <button
                    key={`${opt.value}-${idx}`}
                    type="button"
                    role="option"
                    aria-selected={isSelected}
                    disabled={opt.disabled}
                    onMouseEnter={() => setActiveIdx(idx)}
                    onClick={() => !opt.disabled && selectValue(opt.value)}
                    className={`sf-select-option ${isSelected ? 'is-selected' : ''} ${isActive ? 'is-active' : ''}`}
                  >
                    <span>{opt.label}</span>
                    {isSelected && <Check size={14} className="sf-select-check" aria-hidden="true" />}
                  </button>
                )
              })
            )}
          </div>
        )}
      </div>
    )
  }
)
Select.displayName = 'Select'

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement> & { hasError?: boolean }>(
  ({ className = '', hasError, ...props }, ref) => (
    <textarea
      ref={ref}
      aria-invalid={hasError ? true : undefined}
      className={`form-control form-textarea ${hasError ? 'form-control-error' : ''} ${className}`}
      {...props}
    />
  )
)
Textarea.displayName = 'Textarea'

const WEEKDAYS_FR = ['Lu', 'Ma', 'Me', 'Je', 'Ve', 'Sa', 'Di']

function parseIsoParts(iso: string): Date | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(iso)) return null
  const [y, m, d] = iso.split('-').map(Number)
  const dt = new Date(y, m - 1, d)
  if (dt.getFullYear() !== y || dt.getMonth() !== m - 1 || dt.getDate() !== d) return null
  return dt
}

function buildMonthCells(year: number, month: number): { date: Date; iso: string; inMonth: boolean }[] {
  const firstOfMonth = new Date(year, month, 1)
  // Convert JS Sunday=0..Saturday=6 into Monday=0..Sunday=6
  const startOffset = (firstOfMonth.getDay() + 6) % 7
  const startDate = new Date(year, month, 1 - startOffset)
  const cells: { date: Date; iso: string; inMonth: boolean }[] = []
  for (let i = 0; i < 42; i++) {
    const dt = new Date(startDate.getFullYear(), startDate.getMonth(), startDate.getDate() + i)
    cells.push({
      date: dt,
      iso: toIsoDate(dt),
      inMonth: dt.getMonth() === month
    })
  }
  return cells
}

export function DateInput({
  id,
  value,
  onChange,
  onBlur,
  hasError,
  disabled,
  placeholder = 'jj/mm/aaaa',
  ariaLabel
}: {
  id?: string
  value: string
  onChange: (isoDate: string) => void
  onBlur?: () => void
  hasError?: boolean
  disabled?: boolean
  placeholder?: string
  ariaLabel?: string
}) {
  const [text, setText] = useState(() => isoToFrDate(value))
  const [open, setOpen] = useState(false)
  const [viewDate, setViewDate] = useState<Date>(() => parseIsoParts(value) ?? new Date())
  const wrapRef = useRef<HTMLDivElement>(null)
  const todayIso = toIsoDate(new Date())

  useEffect(() => {
    setText(isoToFrDate(value))
    const parsed = parseIsoParts(value)
    if (parsed) setViewDate(parsed)
  }, [value])

  useEffect(() => {
    if (!open) return
    const onDocClick = (e: MouseEvent) => {
      if (wrapRef.current && !wrapRef.current.contains(e.target as Node)) {
        setOpen(false)
        onBlur?.()
      }
    }
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setOpen(false)
        onBlur?.()
      }
    }
    document.addEventListener('mousedown', onDocClick)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('mousedown', onDocClick)
      document.removeEventListener('keydown', onKey)
    }
  }, [open, onBlur])

  const handleTextChange = (raw: string) => {
    const cleaned = raw.replace(/[^\d/]/g, '').slice(0, 10)
    setText(cleaned)
    if (cleaned === '') {
      onChange('')
      return
    }
    const iso = frDateToIso(cleaned)
    if (iso) {
      onChange(iso)
    } else if (/^\d{4}-\d{2}-\d{2}$/.test(cleaned)) {
      onChange(cleaned)
    }
  }

  const pickIso = (iso: string) => {
    onChange(iso)
    setText(isoToFrDate(iso))
    setOpen(false)
    onBlur?.()
  }

  const clearDate = () => {
    onChange('')
    setText('')
    setOpen(false)
    onBlur?.()
  }

  const shiftMonth = (delta: number) => {
    setViewDate(prev => new Date(prev.getFullYear(), prev.getMonth() + delta, 1))
  }

  const monthTitle = viewDate.toLocaleDateString('fr-FR', { month: 'long', year: 'numeric' })
  const cells = useMemo(() => buildMonthCells(viewDate.getFullYear(), viewDate.getMonth()), [viewDate])

  return (
    <div className={`date-input-wrap ${open ? 'sf-date-open' : ''}`} ref={wrapRef}>
      <input
        id={id}
        type="text"
        inputMode="numeric"
        value={text}
        disabled={disabled}
        placeholder={placeholder}
        aria-label={ariaLabel}
        aria-invalid={hasError ? true : undefined}
        onChange={e => handleTextChange(e.target.value)}
        onBlur={() => {
          if (!open) onBlur?.()
        }}
        className={`form-control date-input-text ${hasError ? 'form-control-error' : ''}`}
      />
      <button
        type="button"
        className={`date-picker-btn ${open ? 'is-open' : ''}`}
        onClick={() => !disabled && setOpen(o => !o)}
        disabled={disabled}
        aria-label="Ouvrir le calendrier"
        aria-expanded={open}
        tabIndex={-1}
      >
        <CalendarDays size={16} />
      </button>

      {open && (
        <div className="sf-cal-popover" role="dialog" aria-label="Sélecteur de date">
          <div className="sf-cal-header">
            <span className="sf-cal-title">{monthTitle}</span>
            <div className="sf-cal-nav">
              <button
                type="button"
                className="sf-cal-nav-btn"
                onClick={() => shiftMonth(-1)}
                aria-label="Mois précédent"
              >
                <ChevronLeft size={15} />
              </button>
              <button
                type="button"
                className="sf-cal-nav-btn"
                onClick={() => shiftMonth(1)}
                aria-label="Mois suivant"
              >
                <ChevronRight size={15} />
              </button>
            </div>
          </div>

          <div className="sf-cal-weekdays">
            {WEEKDAYS_FR.map(d => (
              <span key={d}>{d}</span>
            ))}
          </div>

          <div className="sf-cal-grid">
            {cells.map(cell => {
              const isSelected = cell.iso === value
              const isToday = cell.iso === todayIso
              return (
                <button
                  key={cell.iso}
                  type="button"
                  onClick={() => pickIso(cell.iso)}
                  className={[
                    'sf-cal-day',
                    !cell.inMonth && 'is-outside',
                    isToday && 'is-today',
                    isSelected && 'is-selected'
                  ]
                    .filter(Boolean)
                    .join(' ')}
                >
                  {cell.date.getDate()}
                </button>
              )
            })}
          </div>

          <div className="sf-cal-footer">
            <button type="button" className="sf-cal-foot-btn is-muted" onClick={clearDate}>
              Effacer
            </button>
            <button type="button" className="sf-cal-foot-btn is-primary" onClick={() => pickIso(todayIso)}>
              Aujourd’hui
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

export function SubmitButton({
  loading = false,
  loadingText = 'Enregistrement...',
  disabled = false,
  children,
  className = ''
}: {
  loading?: boolean
  loadingText?: string
  disabled?: boolean
  children: ReactNode
  className?: string
}) {
  return (
    <button
      type="submit"
      disabled={disabled || loading}
      className={`button button-primary ${className}`}
    >
      {loading && <LoaderCircle size={15} className="spin" />}
      {loading ? loadingText : children}
    </button>
  )
}
