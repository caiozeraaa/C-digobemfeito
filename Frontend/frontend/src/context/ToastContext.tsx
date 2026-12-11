import { createContext, useCallback, useContext, useState, type ReactNode } from 'react'

// Avisos rápidos no canto da tela ("Produto salvo.", "Erro ao salvar." ...)
type TipoToast = 'sucesso' | 'erro' | 'info' | 'alerta'
// Botão opcional dentro do aviso (ex.: "Comprovante (PDF)" depois do pagamento)
export interface AcaoToast { rotulo: string; executar: () => Promise<void> | void }
interface Toast { id: number; mensagem: string; tipo: TipoToast; acao?: AcaoToast }

const icones: Record<TipoToast, string> = { sucesso: '✓', erro: '✕', info: '●', alerta: '⚠' }

const ToastContext = createContext<((mensagem: string, tipo?: TipoToast, acao?: AcaoToast) => void) | null>(null)

let proximoId = 1

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([])

  const mostrarToast = useCallback((mensagem: string, tipo: TipoToast = 'sucesso', acao?: AcaoToast) => {
    const id = proximoId++
    // Mantém no máximo 3 avisos na tela
    setToasts((lista) => [...lista.slice(-2), { id, mensagem, tipo, acao }])
    // Cada aviso some sozinho depois de 4 segundos (10 se tiver botão, para dar tempo de clicar)
    setTimeout(() => setToasts((lista) => lista.filter((t) => t.id !== id)), acao ? 10000 : 4000)
  }, [])

  return (
    <ToastContext.Provider value={mostrarToast}>
      {children}
      <div className="toasts" role="status" aria-live="polite">
        {toasts.map((t) => (
          <div key={t.id} className={`toast toast-${t.tipo}`}>
            <span className="toast-icone">{icones[t.tipo]}</span>
            <span>{t.mensagem}</span>
            {t.acao && <BotaoDoToast acao={t.acao} />}
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}

// Mostra "Gerando…" enquanto a ação (ex.: download) não termina
function BotaoDoToast({ acao }: { acao: AcaoToast }) {
  const [rodando, setRodando] = useState(false)
  async function clicar() {
    setRodando(true)
    try { await acao.executar() } finally { setRodando(false) }
  }
  return (
    <button type="button" className="toast-acao" onClick={clicar} disabled={rodando}>
      {rodando ? 'Gerando…' : acao.rotulo}
    </button>
  )
}

// eslint-disable-next-line react-refresh/only-export-components
export function useToast() {
  const ctx = useContext(ToastContext)
  if (!ctx) throw new Error('useToast deve ser usado dentro de ToastProvider')
  return ctx
}
