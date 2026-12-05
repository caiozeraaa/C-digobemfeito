using Microsoft.EntityFrameworkCore;
using Minhaapi.models;

namespace Minhaapi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Venda> Vendas => Set<Venda>();
    
    // ✅ ADICIONADO: Para o EF Core saber que esta entidade existe
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Produto>(entity =>
        {
            entity.ToTable("produtos");
            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.Nome).HasColumnName("nome");
            entity.Property(p => p.Preco).HasColumnName("preco").HasPrecision(10, 2);
            entity.Property(p => p.Estoque).HasColumnName("estoque");
            entity.Property(p => p.Ativo).HasColumnName("ativo");
            entity.Property(p => p.Foto).HasColumnName("foto").HasMaxLength(255);

        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("clientes");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.Nome).HasColumnName("nome");
            entity.Property(c => c.Email).HasColumnName("email");
            entity.Property(c => c.Cpf).HasColumnName("cpf");
            entity.Property(c => c.Ativo).HasColumnName("ativo");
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