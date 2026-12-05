using Minhaapi.models;

namespace Minhaapi.Data;

// Dados iniciais para o sistema funcionar numa máquina nova.
// Roda só em Development (ver Program.cs) e é idempotente:
// antes de inserir, confere se o dado já existe, então rodar de novo não duplica nada.
public static class SeedDados
{
    // Senha de TESTE, documentada no README. Não é segredo: só existe no banco local de desenvolvimento.
    public const string SenhaTeste = "123456";

    public static void Executar(AppDbContext db, ILogger logger, string pastaProjeto)
    {
        GarantirUsuario(db, logger, "Ana Souza", "admin@churrascaria.com", Perfis.Administrador);
        GarantirUsuario(db, logger, "Bruno Lima", "caixa@churrascaria.com", Perfis.Caixa);
        GarantirConfiguracao(db);
        GarantirProdutos(db, logger, pastaProjeto);
        GarantirClientes(db, logger);
        GarantirHistoricoEstoque(db);
        SeedHistorico.Executar(db, logger); // 30 dias de vendas e caixas, só num banco sem vendas
    }

    // O estoque das bebidas do seed aparece no histórico como a primeira entrada (só se o histórico estiver vazio)
    private static void GarantirHistoricoEstoque(AppDbContext db)
    {
        if (db.MovimentacoesEstoque.Any()) return;
        var admin = db.Usuarios.FirstOrDefault(u => u.Email == "admin@churrascaria.com");
        if (admin == null) return;
        var quando = DateTime.Now.Date.AddDays(-29).AddHours(8); // antes do 1º caixa do histórico e dentro da janela de 30 dias
        foreach (var bebida in db.Produtos.Where(p => p.Categoria == Categorias.Bebida && p.Estoque > 0).ToList())
            db.MovimentacoesEstoque.Add(new MovimentacaoEstoque
            {
                ProdutoId = bebida.Id, Tipo = TiposMovimentacaoEstoque.Entrada, Quantidade = bebida.Estoque!.Value,
                EstoqueDepois = bebida.Estoque.Value, Motivo = "Estoque inicial (cadastro)", UsuarioId = admin.Id, CriadoEm = quando,
            });
        db.SaveChanges();
    }

    // Cria o usuário de teste se ele não existir.
    // Se já existir com outro perfil (bancos criados antes da coluna perfil), corrige o perfil.
    private static void GarantirUsuario(AppDbContext db, ILogger logger, string nome, string email, string perfil)
    {
        var usuario = db.Usuarios.FirstOrDefault(u => u.Email == email);
        if (usuario == null)
        {
            db.Usuarios.Add(new Usuario
            {
                Nome = nome,
                Email = email,
                // Nunca gravamos a senha pura: só o hash BCrypt.
                SenhaHash = BCrypt.Net.BCrypt.HashPassword(SenhaTeste),
                Perfil = perfil,
                Ativo = true
            });
            logger.LogInformation("Seed: usuário {Email} criado.", email);
        }
        else if (usuario.Perfil != perfil)
        {
            usuario.Perfil = perfil;
            logger.LogInformation("Seed: perfil de {Email} ajustado para {Perfil}.", email, perfil);
        }
        db.SaveChanges();
    }

    private static void GarantirConfiguracao(AppDbContext db)
    {
        if (db.Configuracoes.Any()) return;
        db.Configuracoes.Add(new Configuracao { Id = 1, FichaObrigatoria = false, VenderSemEstoque = false, LimiteSangria = 200m, SuprimentoExigeSenha = true });
        db.SaveChanges();
    }

    // Preços da seção 4: refeição R$ 20 e marmita R$ 21 com até 3 proteínas; proteína extra R$ 5.
    private static void GarantirProdutos(AppDbContext db, ILogger logger, string pastaProjeto)
    {
        var produtos = new (Produto Produto, string Foto)[]
        {
            (new Produto { Nome = "Refeição no local", Categoria = Categorias.Refeicao, Preco = 20.00m, ProteinasIncluidas = 3 }, "refeicao-local.png"),
            (new Produto { Nome = "Marmita", Categoria = Categorias.Refeicao, Preco = 21.00m, ProteinasIncluidas = 3 }, "marmita.png"),
            (new Produto { Nome = "Proteína extra", Categoria = Categorias.Proteina, Preco = 5.00m }, "proteina-extra.png"),
            (new Produto { Nome = "Refrigerante lata", Categoria = Categorias.Bebida, Preco = 6.00m, Estoque = 48, EstoqueMinimo = 12 }, "refrigerante-lata.png"),
            (new Produto { Nome = "Refrigerante 600 ml", Categoria = Categorias.Bebida, Preco = 8.00m, Estoque = 25, EstoqueMinimo = 10 }, "refrigerante-600.png"),
            (new Produto { Nome = "Suco natural", Categoria = Categorias.Bebida, Preco = 9.00m, Estoque = 6, EstoqueMinimo = 8 }, "suco-natural.png"),
            (new Produto { Nome = "Água", Categoria = Categorias.Bebida, Preco = 4.00m, Estoque = 52, EstoqueMinimo = 16 }, "agua.png"),
            (new Produto { Nome = "Água com gás", Categoria = Categorias.Bebida, Preco = 5.00m, Estoque = 4, EstoqueMinimo = 10 }, "agua-com-gas.png"),
        };

        var origem = Path.Combine(pastaProjeto, "SeedData", "fotos");
        var destino = Path.Combine(pastaProjeto, "uploads", "produtos");
        Directory.CreateDirectory(destino);

        foreach (var (produto, foto) in produtos)
        {
            // A pasta uploads/ não vai para o Git: num clone novo as fotos do seed são copiadas de SeedData/fotos
            var nomeArquivo = "seed-" + foto;
            var arquivoDestino = Path.Combine(destino, nomeArquivo);
            var arquivoOrigem = Path.Combine(origem, foto);
            if (!File.Exists(arquivoDestino) && File.Exists(arquivoOrigem))
                File.Copy(arquivoOrigem, arquivoDestino);

            if (db.Produtos.Any(p => p.Nome == produto.Nome)) continue;

            produto.Ativo = true;
            produto.Foto = File.Exists(arquivoDestino) ? nomeArquivo : null;
            db.Produtos.Add(produto);
            logger.LogInformation("Seed: produto {Nome} criado.", produto.Nome);
        }
        db.SaveChanges();
    }

    // Clientes de exemplo (os mesmos do protótipo). Telefone guardado só com dígitos.
    // E-mails em example.com, domínio reservado que não entrega para ninguém: com o e-mail
    // ligado de verdade, a demo nunca manda comprovante para uma pessoa real por engano.
    private static void GarantirClientes(AppDbContext db, ILogger logger)
    {
        var clientes = new[]
        {
            new Cliente { Nome = "Carlos Mendes", Telefone = "11988881234", Email = "carlos.mendes@example.com", Cpf = "12345678900",
                          Cep = "04567890", Logradouro = "Rua das Acácias", Numero = "120", Bairro = "Vila Nova", Cidade = "São Paulo", Ativo = true },
            new Cliente { Nome = "Fernanda Ribeiro", Telefone = "11977774321", Email = "fernanda.ribeiro@example.com", Ativo = true },
            new Cliente { Nome = "João Pereira", Telefone = "11966669876", Cep = "04001002", Logradouro = "Av. Brasil", Numero = "1500",
                          Bairro = "Jardins", Cidade = "São Paulo", Ativo = true },
            new Cliente { Nome = "Mariana Castro", Telefone = "11955552468", Email = "mariana.castro@example.com", Ativo = true },
            new Cliente { Nome = "Pedro Alves", Telefone = "11944441357", Ativo = false }, // exemplo de cliente desativado
            new Cliente { Nome = "Luciana Dias", Telefone = "11933339753", Ativo = true },
        };

        foreach (var cliente in clientes)
        {
            if (db.Clientes.Any(c => c.Telefone == cliente.Telefone)) continue;
            db.Clientes.Add(cliente);
            logger.LogInformation("Seed: cliente {Nome} criado.", cliente.Nome);
        }
        db.SaveChanges();
    }
}
