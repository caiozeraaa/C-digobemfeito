// Atalhos de teclado ficam desligados enquanto o usuário digita num campo:
// assim digitar "1" no valor recebido não troca a forma de pagamento.
export function digitandoEmCampo(alvo: EventTarget | null): boolean {
  const el = alvo as HTMLElement | null
  if (!el || !el.tagName) return false
  return el.tagName === 'INPUT' || el.tagName === 'TEXTAREA' || el.tagName === 'SELECT' || el.isContentEditable
}
