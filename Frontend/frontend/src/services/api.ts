// api.ts: o axios configurado. toda chamada do front para a api passa por aqui.

// axios: biblioteca que faz as requisicoes http (get, post, put...)
import axios from 'axios'

// cria uma instancia do axios com o endereco base da api
const api = axios.create({
  // o endereco vem do arquivo .env (vite_api_url); se nao tiver, usa a api local na porta 5085
  baseURL: import.meta.env.VITE_API_URL || 'http://localhost:5085/api',
})

// 1o interceptor, o de requisicao: roda antes de toda chamada e coloca o token
api.interceptors.request.use((config) => {
  // le o usuario logado guardado no navegador (salvo pelo authcontext no login)
  const auth = localStorage.getItem('auth')
  // se tem alguem logado
  if (auth) {
    // transforma o texto em objeto e pega so o token
    const { token } = JSON.parse(auth)
    // coloca o cabecalho "authorization: bearer <token>", que a api confere
    config.headers.Authorization = `Bearer ${token}`
  }
  // devolve a configuracao para a requisicao seguir
  return config
})

// 2o interceptor, o de resposta: trata o token vencido ou invalido (erro 401)
// ignora as rotas /auth/ (login e codigo do 2fa): la um erro e so mensagem na tela de login
api.interceptors.response.use(
  // resposta de sucesso: passa direto, sem mexer
  (response) => response,
  // resposta de erro
  (error) => {
    // se foi 401 (a api nao reconhece mais o token) e nao e uma rota de login
    if (
      error.response?.status === 401 &&
      !error.config?.url?.includes('/auth/')
    ) {
      // apaga o login guardado
      localStorage.removeItem('auth')
      // manda o usuario para a tela de login
      window.location.href = '/login'
    }
    // repassa o erro para quem chamou (a tela mostra a mensagem)
    return Promise.reject(error)
  }
)

// exporta a instancia para os outros services usarem (ex.: vendaservice, clienteservice)
export default api
