using Estoque.Domain;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Infrastructure;

public class EstoqueDbContext(DbContextOptions<EstoqueDbContext> options) : DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Produto> Produtos => Set<Produto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var categoria = modelBuilder.Entity<Categoria>();
        categoria.HasKey(c => c.Id);
        categoria.Property(c => c.Nome).HasMaxLength(100).IsRequired();
        categoria.Property(c => c.Descricao).HasMaxLength(300).IsRequired();
        categoria.ToTable("Categorias", t => t.HasCheckConstraint("CK_Categoria_Limite", "\"LimiteEstoque\" >= 0"));
        var produto = modelBuilder.Entity<Produto>();
        produto.HasKey(p => p.Id);
        produto.Property(p => p.Nome).HasMaxLength(100).IsRequired();
        produto.Property(p => p.Preco).HasPrecision(12, 2);
        produto.HasOne(p => p.Categoria).WithMany(c => c.Produtos)
            .HasForeignKey(p => p.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        produto.ToTable("Produtos", t =>
        {
            t.HasCheckConstraint("CK_Produto_Preco", "\"Preco\" >= 0");
            t.HasCheckConstraint("CK_Produto_Quantidade", "\"Quantidade\" >= 0");
        });
    }
}
