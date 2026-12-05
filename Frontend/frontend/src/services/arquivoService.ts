import axios from 'axios'
import api from './api'

// Baixa um arquivo gerado pela API (ex.: CSV) e entrega ao navegador como download.
// Por que não um simples <a href>? Porque a rota exige o token no cabeçalho Authorization,
// e um link comum não manda o token. Então buscamos pelo axios (com o token) e criamos o link na hora.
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
    // Com responseType 'blob', até o erro chega como Blob. Convertemos de volta para { message }
    // para o mensagemDeErro() mostrar o texto que a API mandou.
    if (axios.isAxiosError(erro) && erro.response?.data instanceof Blob) {
      try { erro.response.data = JSON.parse(await erro.response.data.text()) } catch { /* não era JSON */ }
    }
    throw erro
  }
}

// attachment; filename=vendas_2026-12-01_a_2026-12-05.csv; filename*=UTF-8''...
function nomeDoCabecalho(cabecalho?: string): string | null {
  const achado = cabecalho?.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i)
  return achado ? decodeURIComponent(achado[1]) : null
}
