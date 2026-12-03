using Lanchonete.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Lanchonete.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<ItemPedido> ItensPedido => Set<ItemPedido>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Produto>().Property(p => p.Nome).HasMaxLength(100);
        model.Entity<Produto>().Property(p => p.Preco).HasPrecision(10, 2);
        model.Entity<Usuario>().Property(u => u.Email).HasMaxLength(254);
        model.Entity<Usuario>().Property(u => u.SenhaHash).HasMaxLength(300);
        model.Entity<Usuario>().Property(u => u.Perfil).HasMaxLength(20);
        model.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
        model.Entity<Pedido>().Property(p => p.Total).HasPrecision(14, 2);
        model.Entity<Pedido>().HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Pedido>().HasMany(p => p.Itens).WithOne().HasForeignKey(i => i.PedidoId);
        model.Entity<ItemPedido>().HasOne<Produto>().WithMany().HasForeignKey(i => i.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ItemPedido>().Property(i => i.NomeProduto).HasMaxLength(100);
        model.Entity<ItemPedido>().Property(i => i.PrecoUnitario).HasPrecision(10, 2);
        model.Entity<Produto>().HasData(
            new Produto { Id = 1, Nome = "Hambúrguer da casa", Categoria = Categoria.Lanche, Preco = 24.90m },
            new Produto { Id = 2, Nome = "Sanduíche de frango", Categoria = Categoria.Lanche, Preco = 19.50m },
            new Produto { Id = 3, Nome = "Suco de maracujá", Categoria = Categoria.Bebida, Preco = 8.50m },
            new Produto { Id = 4, Nome = "Chá gelado", Categoria = Categoria.Bebida, Preco = 7.00m });
    }
}