import axios from 'axios'

// A API devolve os erros como { message: "..." }.
// Esta função pega essa mensagem, ou usa um texto padrão se a API não respondeu.
export function mensagemDeErro(erro: unknown, padrao = 'Não foi possível concluir. Tente novamente.'): string {
  if (axios.isAxiosError(erro)) {
    const dados = erro.response?.data as { message?: string } | undefined
    if (dados?.message) return dados.message
    if (erro.response?.status === 403) return 'Seu perfil não tem permissão para esta ação.'
    if (!erro.response) return 'Sem conexão com o servidor. A API está ligada?'
  }
  return padrao
}
