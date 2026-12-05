import { createContext, useCallback, useContext, useState, type ReactNode } from 'react'

// Avisos rápidos no canto da tela ("Produto salvo.", "Erro ao salvar." ...)
type TipoToast = 'sucesso' | 'erro' | 'info' | 'alerta'
interface Toast { id: number; mensagem: string; tipo: TipoToast }

const icones: Record<TipoToast, string> = { sucesso: '✓', erro: '✕', info: '●', alerta: '⚠' }

const ToastContext = createContext<((mensagem: string, tipo?: TipoToast) => void) | null>(null)

let proximoId = 1

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([])

  const mostrarToast = useCallback((mensagem: string, tipo: TipoToast = 'sucesso') => {
    const id = proximoId++
    // Mantém no máximo 3 avisos na tela
    setToasts((lista) => [...lista.slice(-2), { id, mensagem, tipo }])
    // Cada aviso some sozinho depois de 4 segundos
    setTimeout(() => setToasts((lista) => lista.filter((t) => t.id !== id)), 4000)
  }, [])

  return (
    <ToastContext.Provider value={mostrarToast}>
      {children}
      <div className="toasts" role="status" aria-live="polite">
        {toasts.map((t) => (
          <div key={t.id} className={`toast toast-${t.tipo}`}>
            <span className="toast-icone">{icones[t.tipo]}</span>
            <span>{t.mensagem}</span>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}

// eslint-disable-next-line react-refresh/only-export-components
export function useToast() {
  const ctx = useContext(ToastContext)
  if (!ctx) throw new Error('useToast deve ser usado dentro de ToastProvider')
  return ctx
}
