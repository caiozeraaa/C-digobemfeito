import axios from 'axios'
import api from './api'

// baixa um arquivo gerado pela api (ex.: csv) e entrega ao navegador como download.
// por que nao um simples <a href>? porque a rota exige o token no cabecalho authorization,
// e um link comum nao manda o token. entao buscamos pelo axios (com o token) e criamos o link na hora.
export async function baixarArquivo(url: string, params: object, nomePadrao: string): Promise<void> {
  try {
    const resposta = await api.get<Blob>(url, { params, responseType: 'blob' })
    const nome = nomeDoCabecalho(resposta.headers['content-disposition']) ?? nomePadrao

    const endereco = URL.createObjectURL(resposta.data)
    const link = document.createElement('a')
    link.href = endereco
    link.download = nome
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(endereco)
  } catch (erro) {
    // com responsetype 'blob', ate o erro chega como blob. convertemos de volta para { message }
    // para o mensagemdeerro() mostrar o texto que a api mandou.
    if (axios.isAxiosError(erro) && erro.response?.data instanceof Blob) {
      try { erro.response.data = JSON.parse(await erro.response.data.text()) } catch { /* nao era json */ }
    }
    throw erro
  }
}

// attachment; filename=vendas_2026-12-01_a_2026-12-05.csv; filename*=utf-8''...
function nomeDoCabecalho(cabecalho?: string): string | null {
  const achado = cabecalho?.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i)
  return achado ? decodeURIComponent(achado[1]) : null
}
