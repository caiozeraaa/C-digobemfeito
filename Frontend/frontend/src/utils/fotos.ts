// A API devolve o caminho da foto (/uploads/produtos/x.png).
// A foto fica no servidor da API, não no do front: por isso juntamos com o endereço da API.
const enderecoApi = (import.meta.env.VITE_API_URL || 'http://localhost:5085/api').replace(/\/api\/?$/, '')

export function urlDaFoto(fotoUrl: string | null | undefined): string | null {
  return fotoUrl ? `${enderecoApi}${fotoUrl}` : null
}
