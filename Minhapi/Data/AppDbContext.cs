// appdbcontext: a classe que representa o banco de dados inteiro.
// cada dbset e uma tabela, e o onmodelcreating diz o nome de cada tabela e coluna, os indices e as chaves estrangeiras.
// as migrations sao geradas a partir daqui (dotnet ef migrations add ...).
//
// entity framework core: dbcontext, dbset, modelbuilder
using Microsoft.EntityFrameworkCore;
// as classes que viram tabelas (produto, cliente, venda...)
using Minhaapi.models;

// a "pasta" logica desta classe
namespace Minhaapi.Data;

// herda de dbcontext: ganha tudo o que o entity framework sabe fazer
public class AppDbContext : DbContext
{
    // construtor: recebe as opcoes (mysql e o endereco do banco) configuradas no program.cs
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // cada dbset abaixo e uma tabela. exn: _context.produtos.where(...) vira um select na tabela produtos
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Venda> Vendas => Set<Venda>();
    public DbSet<ItemVenda> ItensVenda => Set<ItemVenda>();
    public DbSet<Estorno> Estornos => Set<Estorno>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();
    public DbSet<Caixa> Caixas => Set<Caixa>();
    public DbSet<MovimentoCaixa> MovimentosCaixa => Set<MovimentoCaixa>();
    public DbSet<MovimentacaoEstoque> MovimentacoesEstoque => Set<MovimentacaoEstoque>();
    public DbSet<CodigoVerificacao> CodigosVerificacao => Set<CodigoVerificacao>();

    // aqui se descreve como cada classe vira tabela no mysql
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // tabela de produtos (explicada linha a linha; as outras tabelas seguem o mesmo padrao)
        modelBuilder.Entity<Produto>(entity =>
        {
            // nome da tabela no banco
            entity.ToTable("produtos");
            // a propriedade id vira a coluna "id" (chave primaria, numero automatico)
            entity.Property(p => p.Id).HasColumnName("id");
            // nome: texto de ate 100 letras, obrigatorio (not null)
            entity.Property(p => p.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            // categoria como texto ("refeicao", "proteina", "bebida"): facil de ler direto no banco
            entity.Property(p => p.Categoria).HasColumnName("categoria").HasMaxLength(20).IsRequired();
            // preco: decimal(10,2), ou seja, ate 10 digitos com 2 casas de centavos
            entity.Property(p => p.Preco).HasColumnName("preco").HasPrecision(10, 2);
            // quantas proteinas a refeicao inclui (so refeicao usa)
            entity.Property(p => p.ProteinasIncluidas).HasColumnName("proteinas_incluidas");
            // estoque atual (so bebida usa)
            entity.Property(p => p.Estoque).HasColumnName("estoque");
            // estoque minimo: quando o estoque chega nele, o painel avisa
            entity.Property(p => p.EstoqueMinimo).HasColumnName("estoque_minimo");
            // ativo ou desativado (nada e apagado)
            entity.Property(p => p.Ativo).HasColumnName("ativo");
            // nome do arquivo da foto
            entity.Property(p => p.Foto).HasColumnName("foto").HasMaxLength(255);
            // indice: deixa rapida a busca por categoria e ativos (ex.: a lista de bebidas do atendimento)
            entity.HasIndex(p => new { p.Categoria, p.Ativo }).HasDatabaseName("idx_produtos_categoria");
        });

        // tabela de clientes
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("clientes");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            // telefone e cpf guardados so com os digitos (a mascara e coisa da tela)
            entity.Property(c => c.Telefone).HasColumnName("telefone").HasMaxLength(11).IsRequired();
            entity.Property(c => c.Email).HasColumnName("email").HasMaxLength(100);
            entity.Property(c => c.Cpf).HasColumnName("cpf").HasMaxLength(11);
            entity.Property(c => c.Cep).HasColumnName("cep").HasMaxLength(8);
            entity.Property(c => c.Logradouro).HasColumnName("logradouro").HasMaxLength(150);
            entity.Property(c => c.Numero).HasColumnName("numero").HasMaxLength(10);
            entity.Property(c => c.Bairro).HasColumnName("bairro").HasMaxLength(80);
            entity.Property(c => c.Cidade).HasColumnName("cidade").HasMaxLength(80);
            entity.Property(c => c.Ativo).HasColumnName("ativo");
            // indice no nome: deixa a busca por nome mais rapida
            entity.HasIndex(c => c.Nome).HasDatabaseName("idx_clientes_nome");
        });

        // configuracoes: uma linha so (id = 1), criada pelo seed.
        // valuegeneratednever: o id nao e automatico, e sempre 1
        modelBuilder.Entity<Configuracao>(entity =>
        {
            entity.ToTable("configuracoes");
            entity.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(c => c.FichaObrigatoria).HasColumnName("ficha_obrigatoria");
            entity.Property(c => c.VenderSemEstoque).HasColumnName("vender_sem_estoque");
            entity.Property(c => c.LimiteSangria).HasColumnName("limite_sangria").HasPrecision(10, 2);
            entity.Property(c => c.SuprimentoExigeSenha).HasColumnName("suprimento_exige_senha");
        });

        // caixas: abertura, fechamento e os valores do fechamento cego
        modelBuilder.Entity<Caixa>(entity =>
        {
            entity.ToTable("caixas");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.DataOperacional).HasColumnName("data_operacional");
            entity.Property(c => c.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
            entity.Property(c => c.SaldoInicial).HasColumnName("saldo_inicial").HasPrecision(10, 2);
            entity.Property(c => c.AbertoPorId).HasColumnName("aberto_por_id");
            entity.Property(c => c.AbertoEm).HasColumnName("aberto_em");
            entity.Property(c => c.FechadoPorId).HasColumnName("fechado_por_id");
            entity.Property(c => c.FechadoEm).HasColumnName("fechado_em");
            entity.Property(c => c.ValorContado).HasColumnName("valor_contado").HasPrecision(10, 2);
            entity.Property(c => c.ValorEsperado).HasColumnName("valor_esperado").HasPrecision(10, 2);
            entity.Property(c => c.Diferenca).HasColumnName("diferenca").HasPrecision(10, 2);
            // "um caixa aberto por vez" garantido pelo banco: esta coluna calculada vale 1 no caixa
            // aberto e null nos fechados. o indice unico aceita varios null, mas so um 1.
            entity.Property<int?>("UnicoAberto").HasColumnName("unico_aberto")
                .HasComputedColumnSql("(CASE WHEN status = 'Aberto' THEN 1 ELSE NULL END)", stored: true);
            entity.HasIndex("UnicoAberto").IsUnique().HasDatabaseName("ux_caixas_um_aberto");
            entity.HasIndex(c => c.DataOperacional).HasDatabaseName("idx_caixas_data");
            ReferenciaUsuario(entity, c => c.AbertoPorId);
            ReferenciaUsuario(entity, c => c.FechadoPorId);
        });

        // movimentos do caixa: sangria (retirada) e suprimento (reforco de troco)
        modelBuilder.Entity<MovimentoCaixa>(entity =>
        {
            entity.ToTable("movimentos_caixa");
            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.CaixaId).HasColumnName("caixa_id");
            entity.Property(m => m.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();
            entity.Property(m => m.Valor).HasColumnName("valor").HasPrecision(10, 2);
            entity.Property(m => m.Motivo).HasColumnName("motivo").HasMaxLength(200).IsRequired();
            entity.Property(m => m.UsuarioId).HasColumnName("usuario_id");
            entity.Property(m => m.AutorizadoPorId).HasColumnName("autorizado_por_id");
            entity.Property(m => m.CriadoEm).HasColumnName("criado_em");
            // chave estrangeira: todo movimento pertence a um caixa que existe.
            // restrict: o banco nao deixa apagar um caixa que tem movimentos
            entity.HasOne<Caixa>().WithMany().HasForeignKey(m => m.CaixaId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, m => m.UsuarioId);
            ReferenciaUsuario(entity, m => m.AutorizadoPorId);
        });

        // historico do estoque: cada entrada, saida, venda e devolucao vira uma linha aqui
        modelBuilder.Entity<MovimentacaoEstoque>(entity =>
        {
            entity.ToTable("movimentacoes_estoque");
            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.ProdutoId).HasColumnName("produto_id");
            entity.Property(m => m.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();
            entity.Property(m => m.Quantidade).HasColumnName("quantidade");
            entity.Property(m => m.EstoqueDepois).HasColumnName("estoque_depois");
            entity.Property(m => m.Motivo).HasColumnName("motivo").HasMaxLength(200);
            entity.Property(m => m.UsuarioId).HasColumnName("usuario_id");
            entity.Property(m => m.VendaId).HasColumnName("venda_id");
            entity.Property(m => m.CriadoEm).HasColumnName("criado_em");
            // indice para buscar o historico de um produto por data
            entity.HasIndex(m => new { m.ProdutoId, m.CriadoEm }).HasDatabaseName("idx_mov_estoque_produto");
            // chaves estrangeiras: o produto e a venda precisam existir
            entity.HasOne<Produto>().WithMany().HasForeignKey(m => m.ProdutoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Venda>().WithMany().HasForeignKey(m => m.VendaId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, m => m.UsuarioId);
        });

        // vendas (os atendimentos). valores em decimal(10,2): dinheiro nunca em float/double, que erra centavos.
        // as colunas abaixo seguem o mesmo padrao da tabela produtos: nome da coluna, tamanho e precisao
        modelBuilder.Entity<Venda>(entity =>
        {
            entity.ToTable("vendas");
            entity.Property(v => v.Id).HasColumnName("id");
            entity.Property(v => v.Numero).HasColumnName("numero");
            entity.Property(v => v.DataOperacional).HasColumnName("data_operacional");
            entity.Property(v => v.Ficha).HasColumnName("ficha");
            entity.Property(v => v.ClienteId).HasColumnName("cliente_id");
            entity.Property(v => v.UsuarioId).HasColumnName("usuario_id");
            entity.Property(v => v.CaixaId).HasColumnName("caixa_id");
            entity.Property(v => v.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
            entity.Property(v => v.Total).HasColumnName("total").HasPrecision(10, 2);
            entity.Property(v => v.FormaPagamento).HasColumnName("forma_pagamento").HasMaxLength(20);
            entity.Property(v => v.ValorRecebido).HasColumnName("valor_recebido").HasPrecision(10, 2);
            entity.Property(v => v.Troco).HasColumnName("troco").HasPrecision(10, 2);
            entity.Property(v => v.AbertaEm).HasColumnName("aberta_em");
            entity.Property(v => v.ApresentadaEm).HasColumnName("apresentada_em");
            entity.Property(v => v.PagaEm).HasColumnName("paga_em");
            entity.Property(v => v.PagaPorId).HasColumnName("paga_por_id");
            entity.Property(v => v.CanceladaEm).HasColumnName("cancelada_em");
            entity.Property(v => v.CanceladaPorId).HasColumnName("cancelada_por_id");
            entity.Property(v => v.CancelamentoAutorizadoPorId).HasColumnName("cancelamento_autorizado_por_id");
            entity.Property(v => v.MotivoCancelamento).HasColumnName("motivo_cancelamento").HasMaxLength(200);

            // indice unico: o numero do dia nao se repete na mesma data (garantido pelo banco, nao so pelo codigo)
            entity.HasIndex(v => new { v.DataOperacional, v.Numero }).IsUnique().HasDatabaseName("ux_vendas_data_numero");
            // indices para filtrar por status e buscar pela ficha
            entity.HasIndex(v => v.Status).HasDatabaseName("idx_vendas_status");
            entity.HasIndex(v => v.Ficha).HasDatabaseName("idx_vendas_ficha");

            // chaves estrangeiras: o caixa e o cliente da venda precisam existir
            entity.HasOne<Caixa>().WithMany().HasForeignKey(v => v.CaixaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(v => v.Cliente).WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);
            // uma venda tem muitos itens (cada item aponta para a sua venda)
            entity.HasMany(v => v.Itens).WithOne().HasForeignKey(i => i.VendaId).OnDelete(DeleteBehavior.Restrict);
            // quem abriu, quem recebeu, quem cancelou e quem autorizou precisam ser usuarios reais
            ReferenciaUsuario(entity, v => v.UsuarioId);
            ReferenciaUsuario(entity, v => v.PagaPorId);
            ReferenciaUsuario(entity, v => v.CanceladaPorId);
            ReferenciaUsuario(entity, v => v.CancelamentoAutorizadoPorId);
        });

        // itens da venda. o nome e o preco sao copiados do produto na hora da venda:
        // se o preco mudar depois, a venda antiga continua com o valor cobrado
        modelBuilder.Entity<ItemVenda>(entity =>
        {
            entity.ToTable("itens_venda");
            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.VendaId).HasColumnName("venda_id");
            entity.Property(i => i.ProdutoId).HasColumnName("produto_id");
            entity.Property(i => i.ItemPaiId).HasColumnName("item_pai_id");
            entity.Property(i => i.Categoria).HasColumnName("categoria").HasMaxLength(20).IsRequired();
            entity.Property(i => i.NomeProduto).HasColumnName("nome_produto").HasMaxLength(100).IsRequired();
            entity.Property(i => i.PrecoUnitario).HasColumnName("preco_unitario").HasPrecision(10, 2);
            entity.Property(i => i.Quantidade).HasColumnName("quantidade");
            entity.Property(i => i.Proteinas).HasColumnName("proteinas");
            entity.Property(i => i.Subtotal).HasColumnName("subtotal").HasPrecision(10, 2);
            entity.Property(i => i.LancadoEm).HasColumnName("lancado_em");
            entity.Property(i => i.LancadoPorId).HasColumnName("lancado_por_id");
            entity.Property(i => i.Removido).HasColumnName("removido");
            entity.Property(i => i.RemovidoEm).HasColumnName("removido_em");
            entity.Property(i => i.RemovidoPorId).HasColumnName("removido_por_id");
            entity.Property(i => i.RemocaoAutorizadaPorId).HasColumnName("remocao_autorizada_por_id");
            entity.Property(i => i.MotivoRemocao).HasColumnName("motivo_remocao").HasMaxLength(200);
            entity.Property(i => i.RemovidoAposReceber).HasColumnName("removido_apos_receber");

            // chave estrangeira: o produto do item precisa existir
            entity.HasOne<Produto>().WithMany().HasForeignKey(i => i.ProdutoId).OnDelete(DeleteBehavior.Restrict);
            // a proteina extra aponta para a refeicao (chave estrangeira para a mesma tabela)
            entity.HasOne<ItemVenda>().WithMany().HasForeignKey(i => i.ItemPaiId).OnDelete(DeleteBehavior.Restrict);
            // quem lancou, quem removeu e quem autorizou a remocao
            ReferenciaUsuario(entity, i => i.LancadoPorId);
            ReferenciaUsuario(entity, i => i.RemovidoPorId);
            ReferenciaUsuario(entity, i => i.RemocaoAutorizadaPorId);
        });

        // estornos: registro separado; a venda original nao e apagada
        modelBuilder.Entity<Estorno>(entity =>
        {
            entity.ToTable("estornos");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.VendaId).HasColumnName("venda_id");
            entity.Property(e => e.Valor).HasColumnName("valor").HasPrecision(10, 2);
            entity.Property(e => e.Motivo).HasColumnName("motivo").HasMaxLength(200).IsRequired();
            entity.Property(e => e.DevolveuEstoque).HasColumnName("devolveu_estoque");
            entity.Property(e => e.SolicitadoPorId).HasColumnName("solicitado_por_id");
            entity.Property(e => e.AutorizadoPorId).HasColumnName("autorizado_por_id");
            entity.Property(e => e.CaixaId).HasColumnName("caixa_id");
            entity.Property(e => e.CriadoEm).HasColumnName("criado_em");
            // o estorno saiu da gaveta de um caixa que existe
            entity.HasOne<Caixa>().WithMany().HasForeignKey(e => e.CaixaId).OnDelete(DeleteBehavior.Restrict);

            // indice unico: o banco impede um segundo estorno da mesma venda
            entity.HasIndex(e => e.VendaId).IsUnique().HasDatabaseName("ux_estornos_venda");
            // chave estrangeira: a venda estornada precisa existir
            entity.HasOne<Venda>().WithMany().HasForeignKey(e => e.VendaId).OnDelete(DeleteBehavior.Restrict);
            // quem pediu e quem autorizou o estorno
            ReferenciaUsuario(entity, e => e.SolicitadoPorId);
            ReferenciaUsuario(entity, e => e.AutorizadoPorId);
        });

        // usuarios do sistema (administrador e caixa)
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(100).IsRequired();
            // so o hash da senha (bcrypt), nunca a senha pura
            entity.Property(u => u.SenhaHash).HasColumnName("senha_hash").HasMaxLength(255).IsRequired();
            // perfil guardado como texto ("administrador" / "caixa"): facil de ler direto no banco
            entity.Property(u => u.Perfil).HasColumnName("perfil").HasMaxLength(20).IsRequired();
            // ativo comeca como verdadeiro (valor padrao no banco)
            entity.Property(u => u.Ativo).HasColumnName("ativo").HasDefaultValue(true);
            // e-mail unico: e ele que identifica o usuario no login
            entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ux_usuarios_email");
        });

        // 2fa do administrador: guarda so o hash do codigo de 6 digitos
        modelBuilder.Entity<CodigoVerificacao>(entity =>
        {
            // as colunas: de quem e, hash do codigo, validade, quando foi usado e quantas tentativas
            entity.ToTable("codigos_verificacao");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.UsuarioId).HasColumnName("usuario_id");
            entity.Property(c => c.CodigoHash).HasColumnName("codigo_hash").HasMaxLength(255).IsRequired();
            entity.Property(c => c.ExpiraEm).HasColumnName("expira_em");
            entity.Property(c => c.UsadoEm).HasColumnName("usado_em");
            entity.Property(c => c.Tentativas).HasColumnName("tentativas").HasDefaultValue(0);
            // chave estrangeira: o usuario precisa existir
            entity.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            // indice para achar rapido os codigos de um usuario
            entity.HasIndex(c => c.UsuarioId).HasDatabaseName("ix_codigos_verificacao_usuario");
        });
    }

    // metodo de apoio: cria a chave estrangeira para a tabela usuarios.
    // garante que "quem fez" e "quem autorizou" sao usuarios reais.
    // recebe a tabela e qual campo aponta para o usuario
    private static void ReferenciaUsuario<T>(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> entity,
        System.Linq.Expressions.Expression<Func<T, object?>> chave) where T : class
    {
        // has one usuario + foreign key: o valor do campo precisa ser o id de um usuario real
        entity.HasOne<Usuario>().WithMany().HasForeignKey(chave).OnDelete(DeleteBehavior.Restrict);
    }
}