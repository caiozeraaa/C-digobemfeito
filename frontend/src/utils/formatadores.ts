export const formatarMoeda = (v: number) =>
  v.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })

// "2026-10-30T00:00:00" → "30/10" (sem new Date → sem bug de fuso!)
export const formatarDiaMes = (iso: string) =>
  `${iso.slice(8, 10)}/${iso.slice(5, 7)}`

export const formatarDataHora = (iso: string) =>
  new Date(iso).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' })
export const formatarHora = (iso: string) =>
  new Date(iso).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })

// "2026-12-05" → "05/12/2026" (sem new Date → sem bug de fuso)
export const formatarData = (iso: string) => `${iso.slice(8, 10)}/${iso.slice(5, 7)}/${iso.slice(0, 4)}`

// Data de hoje no formato da API ("2026-12-05"), no fuso do computador
export function hojeIso(deslocamentoDias = 0): string {
  const d = new Date()
  d.setDate(d.getDate() + deslocamentoDias)
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
}
