import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'

export interface ToastItem {
  id: number
  message: string
  tone: 'error' | 'success' | 'info'
}

type ToastListener = (message: string, tone: 'error' | 'success' | 'info') => void
let globalListener: ToastListener | null = null

export function showToast(message: string, tone: 'error' | 'success' | 'info' = 'info') {
  globalListener?.(message, tone)
}

const ToastContext = createContext<{ notify: (message: string, tone?: 'error' | 'success' | 'info') => void }>({
  notify: () => {}
})

export function useToast() {
  return useContext(ToastContext)
}

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([])

  const notify = useCallback((message: string, tone: 'error' | 'success' | 'info' = 'info') => {
    const id = Date.now() + Math.floor(Math.random() * 1000)
    setItems(prev => [...prev, { id, message, tone }])
    setTimeout(() => {
      setItems(prev => prev.filter(x => x.id !== id))
    }, 4500)
  }, [])

  useEffect(() => {
    globalListener = notify
    return () => {
      if (globalListener === notify) globalListener = null
    }
  }, [notify])

  return (
    <ToastContext.Provider value={{ notify }}>
      {children}
      {items.length > 0 && (
        <div
          aria-live="polite"
          style={{
            position: 'fixed',
            bottom: 20,
            right: 20,
            zIndex: 9999,
            display: 'flex',
            flexDirection: 'column',
            gap: 8,
            maxWidth: 380
          }}
        >
          {items.map(t => (
            <div
              key={t.id}
              role="status"
              style={{
                padding: '12px 16px',
                borderRadius: 10,
                background: t.tone === 'error' ? '#991b1b' : t.tone === 'success' ? '#166534' : '#1f2937',
                color: '#ffffff',
                fontSize: 14,
                boxShadow: '0 8px 24px rgba(0,0,0,0.18)'
              }}
            >
              {t.message}
            </div>
          ))}
        </div>
      )}
    </ToastContext.Provider>
  )
}
