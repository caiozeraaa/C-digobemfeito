using System.Net.Mail;
using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

// Regras do cliente: nome e telefone obrigatórios; o resto é opcional.
// Cliente com vendas não pode ser apagado: é desativado (some da busca do atendimento).
public class ClienteService : IClienteService
{
    private readonly IClienteRepository _repo;

    public ClienteService(IClienteRepository repo) => _repo = repo;

    public List<Cliente> Listar(string? busca, bool apenasAtivos) => _repo.Listar(busca, apenasAtivos);

    public Cliente? GetById(int id) => _repo.GetById(id);

    public Cliente Criar(ClienteRequest req)
    {
        var cliente = new Cliente();
        PreencherEValidar(cliente, req);
        _repo.Add(cliente);
        return cliente;
    }

    public Cliente Atualizar(int id, ClienteRequest req)
    {
        var cliente = _repo.GetById(id) ?? throw new KeyNotFoundException("Cliente não encontrado.");
        PreencherEValidar(cliente, req);
        _repo.Update(cliente);
        return cliente;
    }

    public Cliente AlterarAtivo(int id, bool ativo)
    {
        var cliente = _repo.GetById(id) ?? throw new KeyNotFoundException("Cliente não encontrado.");
        cliente.Ativo = ativo;
        _repo.Update(cliente);
        return cliente;
    }

    private static void PreencherEValidar(Cliente cliente, ClienteRequest req)
    {
        var nome = (req.Nome ?? "").Trim();
        if (nome.Length == 0) throw new ArgumentException("Informe o nome do cliente.");
        if (nome.Length > 100) throw new ArgumentException("O nome pode ter no máximo 100 caracteres.");

        // Telefone, CPF e CEP são guardados só com os dígitos: a máscara é só da tela
        var telefone = SoDigitos(req.Telefone);
        if (telefone is null || telefone.Length < 10 || telefone.Length > 11)
            throw new ArgumentException("Informe um telefone com DDD (10 ou 11 dígitos).");

        var cpf = SoDigitos(req.Cpf);
        if (cpf is not null && cpf.Length != 11) throw new ArgumentException("O CPF deve ter 11 dígitos.");

        var cep = SoDigitos(req.Cep);
        if (cep is not null && cep.Length != 8) throw new ArgumentException("O CEP deve ter 8 dígitos.");

        var email = Vazio(req.Email);
        if (email is not null && !EmailValido(email)) throw new ArgumentException("E-mail inválido.");

        cliente.Nome = nome;
        cliente.Telefone = telefone;
        cliente.Email = email;
        cliente.Cpf = cpf;
        cliente.Cep = cep;
        cliente.Logradouro = Limitar(Vazio(req.Logradouro), 150);
        cliente.Numero = Limitar(Vazio(req.Numero), 10);
        cliente.Bairro = Limitar(Vazio(req.Bairro), 80);
        cliente.Cidade = Limitar(Vazio(req.Cidade), 80);
    }

    // Texto vazio vira null, para o banco não guardar "" no lugar de "não informado"
    private static string? Vazio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static string? SoDigitos(string? texto)
    {
        var digitos = new string((texto ?? "").Where(char.IsDigit).ToArray());
        return digitos.Length == 0 ? null : digitos;
    }

    private static string? Limitar(string? texto, int max)
    {
        if (texto is not null && texto.Length > max)
            throw new ArgumentException($"Um dos campos de endereço passou de {max} caracteres.");
        return texto;
    }

    private static bool EmailValido(string email)
    {
        if (email.Length > 100) return false;
        try { return new MailAddress(email).Address == email; }
        catch (FormatException) { return false; }
    }
}
