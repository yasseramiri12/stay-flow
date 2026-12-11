import { forwardRef, useId, useRef, useState, useEffect, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react'
import { CalendarDays, LoaderCircle } from 'lucide-react'
import { frDateToIso, isoToFrDate } from '../lib/format'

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

export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement> & { hasError?: boolean }>(
  ({ className = '', hasError, children, ...props }, ref) => (
    <select
      ref={ref}
      aria-invalid={hasError ? true : undefined}
      className={`form-control ${hasError ? 'form-control-error' : ''} ${className}`}
      {...props}
    >
      {children}
    </select>
  )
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
  const nativeRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    setText(isoToFrDate(value))
  }, [value])

  const handleTextChange = (raw: string) => {
    // Allow typing digits and slashes naturally; auto-insert '/' at 2 and 5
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

  const openPicker = () => {
    const el = nativeRef.current
    if (!el || disabled) return
    if (typeof el.showPicker === 'function') {
      el.showPicker()
    } else {
      el.focus()
      el.click()
    }
  }

  return (
    <div className="date-input-wrap">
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
        onBlur={onBlur}
        className={`form-control date-input-text ${hasError ? 'form-control-error' : ''}`}
      />
      <button
        type="button"
        className="date-picker-btn"
        onClick={openPicker}
        disabled={disabled}
        aria-label="Ouvrir le calendrier"
        tabIndex={-1}
      >
        <CalendarDays size={16} />
      </button>
      <input
        ref={nativeRef}
        type="date"
        lang="fr-FR"
        value={/^\d{4}-\d{2}-\d{2}$/.test(value) ? value : ''}
        onChange={e => onChange(e.target.value)}
        tabIndex={-1}
        aria-hidden="true"
        className="date-native-hidden"
      />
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
