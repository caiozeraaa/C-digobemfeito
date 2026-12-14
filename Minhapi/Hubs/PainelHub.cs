using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Minhaapi.models;

namespace Minhaapi.Hubs;

// canal de tempo real do painel do dono (endereco /hubs/painel).
// so o administrador conecta: o token jwt e conferido na conexao, igual as rotas da api.
// o hub nao tem metodos: quem fala e o servidor (notificacaoservice), o navegador so escuta.
[Authorize(Roles = Perfis.Administrador)]
public class PainelHub : Hub
{
}
