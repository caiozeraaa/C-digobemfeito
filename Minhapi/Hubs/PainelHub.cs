using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Minhaapi.models;

namespace Minhaapi.Hubs;

// Canal de tempo real do Painel do Dono (endereço /hubs/painel).
// Só o Administrador conecta: o token JWT é conferido na conexão, igual às rotas da API.
// O hub não tem métodos: quem fala é o servidor (NotificacaoService), o navegador só escuta.
[Authorize(Roles = Perfis.Administrador)]
public class PainelHub : Hub
{
}
