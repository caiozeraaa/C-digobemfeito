import { useEffect, useState, type FormEvent } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import { Carregando, ErroEstado } from '../components/comum/Estados'
import { configuracaoService, type Configuracao } from '../services/configuracaoService'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { lerValor } from '../utils/formatadores'
import '../styles/caixa.css'

// Regras do dia a dia que o dono pode mudar (só Administrador). Valem na hora, para todos.
function ConfiguracoesPage() {
  const mostrarToast = useToast()
  const [config, setConfig] = useState<Configuracao | null>(null)
  const [limite, setLimite] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [erroLimite, setErroLimite] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [salvando, setSalvando] = useState(false)

  useEffect(() => {
    let ativo = true
    configuracaoService.obter()
      .then((c) => { if (ativo) { setConfig(c); setLimite(c.limiteSangria.toFixed(2).replace('.', ',')); setErro(null) } })
      .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar as configurações.')) })
    return () => { ativo = false }
  }, [recarregar])

  async function salvar(e: FormEvent) {
    e.preventDefault()
    if (!config || salvando) return
    const valor = lerValor(limite)
    if (Number.isNaN(valor) || valor < 0) { setErroLimite('Informe um valor de 0 ou mais (ex.: 200,00).'); return }
    setErroLimite(null)
    setSalvando(true)
    try {
      const salva = await configuracaoService.salvar({ ...config, limiteSangria: valor })
      setConfig(salva)
      setLimite(salva.limiteSangria.toFixed(2).replace('.', ','))
      mostrarToast('Configurações salvas.')
    } catch (err) {
      mostrarToast(mensagemDeErro(err), 'erro')
    } finally {
      setSalvando(false)
    }
  }

  const cabecalho = <CabecalhoPagina titulo="Configurações" subtitulo="Regras do atendimento e do caixa" />
  if (erro && !config) return <div className="tela">{cabecalho}<ErroEstado texto={erro} aoTentarDeNovo={() => setRecarregar((n) => n + 1)} /></div>
  if (!config) return <div className="tela">{cabecalho}<Carregando /></div>

  const alternar = (campo: 'fichaObrigatoria' | 'venderSemEstoque' | 'suprimentoExigeSenha') =>
    setConfig({ ...config, [campo]: !config[campo] })

  return (
    <div className="tela">
      {cabecalho}
      <form className="cartao config-lista" onSubmit={salvar} noValidate>
        <label className="config-item">
          <div><strong>Ficha obrigatória</strong><span className="suave">Todo atendimento precisa do número da ficha física.</span></div>
          <input type="checkbox" checked={config.fichaObrigatoria} onChange={() => alternar('fichaObrigatoria')} />
        </label>
        <label className="config-item">
          <div><strong>Vender bebida sem estoque</strong><span className="suave">Se ligado, deixa lançar bebida mesmo com o estoque zerado (o estoque fica negativo).</span></div>
          <input type="checkbox" checked={config.venderSemEstoque} onChange={() => alternar('venderSemEstoque')} />
        </label>
        <label className="config-item">
          <div><strong>Suprimento exige senha do Administrador</strong><span className="suave">Colocar dinheiro na gaveta pede e-mail e senha do dono.</span></div>
          <input type="checkbox" checked={config.suprimentoExigeSenha} onChange={() => alternar('suprimentoExigeSenha')} />
        </label>
        <div className="config-item">
          <div>
            <strong><label htmlFor="cfgLimite">Limite de sangria sem autorização</label></strong>
            <span className="suave">Soma das retiradas por caixa que o operador faz sozinho. Acima disso, pede a senha do Administrador.</span>
            {erroLimite && <div className="erro-campo">{erroLimite}</div>}
          </div>
          <div className="campo"><input id="cfgLimite" inputMode="decimal" value={limite} onChange={(e) => setLimite(e.target.value)} /></div>
        </div>
        <div className="config-rodape">
          <button type="submit" className="btn btn-primario" disabled={salvando}>{salvando ? 'Salvando…' : 'Salvar'}</button>
        </div>
      </form>
    </div>
  )
}

export default ConfiguracoesPage
