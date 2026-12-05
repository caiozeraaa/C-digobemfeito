using Microsoft.EntityFrameworkCore;
using Minhaapi.models;

namespace Minhaapi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Produto>(entity =>
        {
            entity.ToTable("produtos");
            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            // Categoria como texto ("Refeicao", "Proteina", "Bebida"): fácil de ler direto no banco
            entity.Property(p => p.Categoria).HasColumnName("categoria").HasMaxLength(20).IsRequired();
            entity.Property(p => p.Preco).HasColumnName("preco").HasPrecision(10, 2);
            entity.Property(p => p.ProteinasIncluidas).HasColumnName("proteinas_incluidas");
            entity.Property(p => p.Estoque).HasColumnName("estoque");
            entity.Property(p => p.EstoqueMinimo).HasColumnName("estoque_minimo");
            entity.Property(p => p.Ativo).HasColumnName("ativo");
            entity.Property(p => p.Foto).HasColumnName("foto").HasMaxLength(255);
            entity.HasIndex(p => new { p.Categoria, p.Ativo }).HasDatabaseName("idx_produtos_categoria");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("clientes");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            // Telefone e CPF guardados só com os dígitos (a máscara é coisa da tela)
            entity.Property(c => c.Telefone).HasColumnName("telefone").HasMaxLength(11).IsRequired();
            entity.Property(c => c.Email).HasColumnName("email").HasMaxLength(100);
            entity.Property(c => c.Cpf).HasColumnName("cpf").HasMaxLength(11);
            entity.Property(c => c.Cep).HasColumnName("cep").HasMaxLength(8);
            entity.Property(c => c.Logradouro).HasColumnName("logradouro").HasMaxLength(150);
            entity.Property(c => c.Numero).HasColumnName("numero").HasMaxLength(10);
            entity.Property(c => c.Bairro).HasColumnName("bairro").HasMaxLength(80);
            entity.Property(c => c.Cidade).HasColumnName("cidade").HasMaxLength(80);
            entity.Property(c => c.Ativo).HasColumnName("ativo");
            entity.HasIndex(c => c.Nome).HasDatabaseName("idx_clientes_nome");
        });

        // Configurações: uma linha só (id = 1), criada pelo seed
        modelBuilder.Entity<Configuracao>(entity =>
        {
            entity.ToTable("configuracoes");
            entity.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(c => c.FichaObrigatoria).HasColumnName("ficha_obrigatoria");
            entity.Property(c => c.VenderSemEstoque).HasColumnName("vender_sem_estoque");
            entity.Property(c => c.LimiteSangria).HasColumnName("limite_sangria").HasPrecision(10, 2);
            entity.Property(c => c.SuprimentoExigeSenha).HasColumnName("suprimento_exige_senha");
        });

        // Caixas (fase de operação)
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
            // "Um caixa aberto por vez" garantido pelo BANCO: esta coluna calculada vale 1 no caixa
            // aberto e NULL nos fechados. O índice único aceita vários NULL, mas só um 1.
            entity.Property<int?>("UnicoAberto").HasColumnName("unico_aberto")
                .HasComputedColumnSql("(CASE WHEN status = 'Aberto' THEN 1 ELSE NULL END)", stored: true);
            entity.HasIndex("UnicoAberto").IsUnique().HasDatabaseName("ux_caixas_um_aberto");
            entity.HasIndex(c => c.DataOperacional).HasDatabaseName("idx_caixas_data");
            ReferenciaUsuario(entity, c => c.AbertoPorId);
            ReferenciaUsuario(entity, c => c.FechadoPorId);
        });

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
            entity.HasOne<Caixa>().WithMany().HasForeignKey(m => m.CaixaId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, m => m.UsuarioId);
            ReferenciaUsuario(entity, m => m.AutorizadoPorId);
        });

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
            entity.HasIndex(m => new { m.ProdutoId, m.CriadoEm }).HasDatabaseName("idx_mov_estoque_produto");
            entity.HasOne<Produto>().WithMany().HasForeignKey(m => m.ProdutoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Venda>().WithMany().HasForeignKey(m => m.VendaId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, m => m.UsuarioId);
        });

        // Atendimentos (vendas). Valores em decimal(10,2): dinheiro nunca em float/double.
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

            // O número do dia não se repete na mesma data (garantido pelo banco, não só pelo código)
            entity.HasIndex(v => new { v.DataOperacional, v.Numero }).IsUnique().HasDatabaseName("ux_vendas_data_numero");
            entity.HasIndex(v => v.Status).HasDatabaseName("idx_vendas_status");
            entity.HasIndex(v => v.Ficha).HasDatabaseName("idx_vendas_ficha");

            entity.HasOne<Caixa>().WithMany().HasForeignKey(v => v.CaixaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(v => v.Cliente).WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(v => v.Itens).WithOne().HasForeignKey(i => i.VendaId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, v => v.UsuarioId);
            ReferenciaUsuario(entity, v => v.PagaPorId);
            ReferenciaUsuario(entity, v => v.CanceladaPorId);
            ReferenciaUsuario(entity, v => v.CancelamentoAutorizadoPorId);
        });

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

            entity.HasOne<Produto>().WithMany().HasForeignKey(i => i.ProdutoId).OnDelete(DeleteBehavior.Restrict);
            // A proteína extra aponta para a refeição (mesma tabela)
            entity.HasOne<ItemVenda>().WithMany().HasForeignKey(i => i.ItemPaiId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, i => i.LancadoPorId);
            ReferenciaUsuario(entity, i => i.RemovidoPorId);
            ReferenciaUsuario(entity, i => i.RemocaoAutorizadaPorId);
        });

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
            entity.HasOne<Caixa>().WithMany().HasForeignKey(e => e.CaixaId).OnDelete(DeleteBehavior.Restrict);

            // Índice único: o banco impede um segundo estorno da mesma venda
            entity.HasIndex(e => e.VendaId).IsUnique().HasDatabaseName("ux_estornos_venda");
            entity.HasOne<Venda>().WithMany().HasForeignKey(e => e.VendaId).OnDelete(DeleteBehavior.Restrict);
            ReferenciaUsuario(entity, e => e.SolicitadoPorId);
            ReferenciaUsuario(entity, e => e.AutorizadoPorId);
        });

        // Usuários do sistema (substitui a antiga tabela funcionario)
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(100).IsRequired();
            entity.Property(u => u.SenhaHash).HasColumnName("senha_hash").HasMaxLength(255).IsRequired();
            // Perfil guardado como texto ("Administrador" / "Caixa"): fácil de ler direto no banco.
            entity.Property(u => u.Perfil).HasColumnName("perfil").HasMaxLength(20).IsRequired();
            entity.Property(u => u.Ativo).HasColumnName("ativo").HasDefaultValue(true);
            // E-mail único: é ele que identifica o usuário no login.
            entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ux_usuarios_email");
        });

        // 2FA do Administrador: guarda só o hash do código (seção 5, "codigos_verificacao")
        modelBuilder.Entity<CodigoVerificacao>(entity =>
        {
            entity.ToTable("codigos_verificacao");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.UsuarioId).HasColumnName("usuario_id");
            entity.Property(c => c.CodigoHash).HasColumnName("codigo_hash").HasMaxLength(255).IsRequired();
            entity.Property(c => c.ExpiraEm).HasColumnName("expira_em");
            entity.Property(c => c.UsadoEm).HasColumnName("usado_em");
            entity.Property(c => c.Tentativas).HasColumnName("tentativas").HasDefaultValue(0);
            entity.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(c => c.UsuarioId).HasDatabaseName("ix_codigos_verificacao_usuario");
        });
    }

    // Chave estrangeira para usuarios: garante que "quem fez" e "quem autorizou" são usuários reais.
    private static void ReferenciaUsuario<T>(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> entity,
        System.Linq.Expressions.Expression<Func<T, object?>> chave) where T : class
    {
        entity.HasOne<Usuario>().WithMany().HasForeignKey(chave).OnDelete(DeleteBehavior.Restrict);
    }
}