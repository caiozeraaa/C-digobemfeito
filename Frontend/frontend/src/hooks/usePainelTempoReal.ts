import { useEffect, useRef, useState } from 'react'
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import type { AvisoPainel } from '../types/Painel'

export type EstadoConexao = 'conectando' | 'ao-vivo' | 'reconectando'

// Endereço do hub: o mesmo servidor da API, mas em /hubs/painel (fora do /api)
const URL_HUB = (import.meta.env.VITE_API_URL || 'http://localhost:5085/api').replace(/\/api\/?$/, '') + '/hubs/painel'

function tokenAtual(): string {
  const auth = localStorage.getItem('auth')
  return auth ? JSON.parse(auth).token : ''
}

// Liga o painel ao SignalR: cada vez que o servidor avisa (venda paga, cancelada, estornada
// ou bebida no estoque mínimo), chama aoAvisar. Devolve o estado da conexão para a tela mostrar.
export function usePainelTempoReal(aoAvisar: (aviso: AvisoPainel) => void): EstadoConexao {
  const [estado, setEstado] = useState<EstadoConexao>('conectando')

  // Guarda sempre a versão mais nova do callback sem reconectar a cada renderização
  const callback = useRef(aoAvisar)
  useEffect(() => { callback.current = aoAvisar }, [aoAvisar])

  useEffect(() => {
    const conexao = new HubConnectionBuilder()
      // O WebSocket não aceita cabeçalho Authorization: o token vai na URL e a API lê só em /hubs
      .withUrl(URL_HUB, { accessTokenFactory: tokenAtual })
      // Caiu a rede ou reiniciou a API? Tenta de novo: na hora, 2 s, 5 s e depois a cada 10 s, sem desistir
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: (c) => [0, 2000, 5000][c.previousRetryCount] ?? 10000 })
      .configureLogging(LogLevel.None) // o estado aparece na tela; sem poluir o console
      .build()

    conexao.on('PainelAtualizado', (aviso: AvisoPainel) => callback.current(aviso))
    conexao.onreconnecting(() => setEstado('reconectando'))
    conexao.onreconnected(() => setEstado('ao-vivo'))

    let encerrado = false
    let espera: ReturnType<typeof setTimeout> | undefined
    // A reconexão automática só vale depois da 1ª conexão. Se a API estiver desligada
    // quando a tela abrir, tentamos de novo a cada 5 s até conseguir.
    async function conectar() {
      try {
        await conexao.start()
        if (!encerrado) setEstado('ao-vivo')
      } catch {
        if (!encerrado) { setEstado('reconectando'); espera = setTimeout(conectar, 5000) }
      }
    }
    conexao.onclose(() => { if (!encerrado) { setEstado('reconectando'); espera = setTimeout(conectar, 5000) } })
    conectar()

    // Ao sair da tela: fecha a conexão (e cancela uma tentativa agendada)
    return () => {
      encerrado = true
      clearTimeout(espera)
      if (conexao.state !== HubConnectionState.Disconnected) conexao.stop()
    }
  }, [])

  return estado
}
