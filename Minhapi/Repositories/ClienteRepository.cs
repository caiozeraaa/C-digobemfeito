using Microsoft.EntityFrameworkCore;
using Minhaapi.Data;
using Minhaapi.models;
using Minhaapi.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly AppDbContext _context;

    public ClienteRepository(AppDbContext context) => _context = context;

    // Busca por nome, e-mail, telefone ou CPF. A busca é feita no banco (não traz todos para filtrar na tela).
    public List<Cliente> Listar(string? busca, bool apenasAtivos)
    {
        var consulta = _context.Clientes.AsNoTracking().AsQueryable();

        if (apenasAtivos)
            consulta = consulta.Where(c => c.Ativo);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var texto = busca.Trim();
            var digitos = new string(texto.Where(char.IsDigit).ToArray());
            // Telefone ou CPF só quando o texto tem apenas dígitos e símbolos de máscara: "(11) 98888-1234", "123.456.789-00".
            // Qualquer outro texto (ex.: um e-mail com números, "joao2@gmail.com") procura no nome e no e-mail.
            var pareceNumero = digitos.Length > 0 && texto.All(ch => char.IsDigit(ch) || " ()-./".Contains(ch));
            consulta = pareceNumero
                ? consulta.Where(c => c.Telefone.Contains(digitos) || (c.Cpf != null && c.Cpf.Contains(digitos)))
                : consulta.Where(c => c.Nome.Contains(texto) || (c.Email != null && c.Email.Contains(texto)));
        }

        return consulta.OrderBy(c => c.Nome).Take(200).ToList();
    }

    public Cliente? GetById(int id)
        => _context.Clientes.AsNoTracking().FirstOrDefault(c => c.Id == id);

    public void Add(Cliente cliente)
    {
        _context.Clientes.Add(cliente);
        _context.SaveChanges();
    }

    public void Update(Cliente cliente)
    {
        _context.Clientes.Update(cliente);
        _context.SaveChanges();
    }
}
