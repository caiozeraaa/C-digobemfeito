// a api devolve o caminho da foto (/uploads/produtos/x.png).
// a foto fica no servidor da api, nao no do front: por isso juntamos com o endereco da api.
const enderecoApi = (import.meta.env.VITE_API_URL || 'http://localhost:5085/api').replace(/\/api\/?$/, '')

export function urlDaFoto(fotoUrl: string | null | undefined): string | null {
  return fotoUrl ? `${enderecoApi}${fotoUrl}` : null
}
