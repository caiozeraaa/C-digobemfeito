import type { CSSProperties } from 'react'

// Estilo de "cartão" reaproveitado em todos os blocos (usa as variáveis do tema)
export const painel: CSSProperties = {
  background: 'var(--bg-card)',
  border: '1px solid var(--border)',
  borderRadius: 'var(--radius)',
  padding: 16,
  boxShadow: 'var(--shadow)'
}

// Caixinha que aparece ao passar o mouse nos gráficos
export const tooltipEstilo: CSSProperties = {
  background: 'var(--bg-card)',
  border: '1px solid var(--border)',
  borderRadius: 8,
  color: 'var(--text)'
}
