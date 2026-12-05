using Microsoft.EntityFrameworkCore;
using Minhaapi.models;

namespace Minhaapi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Venda> Vendas => Set<Venda>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();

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
        });

        modelBuilder.Entity<Venda>(entity =>
        {
            entity.ToTable("vendas");
            entity.Property(v => v.Id).HasColumnName("id");
            entity.Property(v => v.ClienteId).HasColumnName("cliente_id");
            entity.Property(v => v.ProdutoId).HasColumnName("produto_id");
            entity.Property(v => v.Quantidade).HasColumnName("quantidade");
            entity.Property(v => v.PrecoUnitario).HasColumnName("preco_unitario").HasPrecision(10, 2);
            entity.Property(v => v.ValorTotal).HasColumnName("valor_total").HasPrecision(10, 2);
            entity.Property(v => v.DataVenda).HasColumnName("data_venda");
            entity.HasIndex(v => v.DataVenda).HasDatabaseName("idx_vendas_data");


            entity.HasOne<Cliente>()
                  .WithMany()
                  .HasForeignKey(v => v.ClienteId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Produto>()
                  .WithMany()
                  .HasForeignKey(v => v.ProdutoId)
                  .OnDelete(DeleteBehavior.Restrict);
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
    }
}