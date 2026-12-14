import axios from 'axios'

// a api devolve os erros como { message: "..." }.
// esta funcao pega essa mensagem, ou usa um texto padrao se a api nao respondeu.
export function mensagemDeErro(erro: unknown, padrao = 'Não foi possível concluir. Tente novamente.'): string {
  if (axios.isAxiosError(erro)) {
    const dados = erro.response?.data as { message?: string } | undefined
    if (dados?.message) return dados.message
    if (erro.response?.status === 403) return 'Seu perfil não tem permissão para esta ação.'
    if (!erro.response) return 'Sem conexão com o servidor. A API está ligada?'
  }
  return padrao
}
