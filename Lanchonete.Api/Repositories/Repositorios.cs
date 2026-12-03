using Lanchonete.Api.Data;
using Lanchonete.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Lanchonete.Api.Repositories;

public interface IProdutoRepository
{
    Task<List<Produto>> Listar(bool inativos, CancellationToken ct);
    Task<Produto?> Buscar(int id, CancellationToken ct);
    Task<List<Produto>> BuscarAtivos(int[] ids, CancellationToken ct);
    Task Salvar(Produto produto, CancellationToken ct);
}

public sealed class ProdutoRepository(AppDbContext db) : IProdutoRepository
{
    public Task<List<Produto>> Listar(bool inativos, CancellationToken ct) =>
        db.Produtos.AsNoTracking().Where(p => inativos || p.Ativo).OrderBy(p => p.Id).ToListAsync(ct);
    public Task<Produto?> Buscar(int id, CancellationToken ct) =>
        db.Produtos.SingleOrDefaultAsync(p => p.Id == id, ct);
    public Task<List<Produto>> BuscarAtivos(int[] ids, CancellationToken ct) =>
        db.Produtos.AsNoTracking().Where(p => p.Ativo && Enumerable.Contains(ids, p.Id)).ToListAsync(ct);
    public async Task Salvar(Produto produto, CancellationToken ct)
    {
        if (produto.Id == 0) db.Produtos.Add(produto);
        await db.SaveChangesAsync(ct);
    }
}

public interface IPedidoRepository
{
    Task<List<Pedido>> Listar(int? usuarioId, CancellationToken ct);
    Task<Pedido?> Buscar(int id, int? usuarioId, CancellationToken ct);
    Task Salvar(Pedido pedido, CancellationToken ct);
}

public sealed class PedidoRepository(AppDbContext db) : IPedidoRepository
{
    private IQueryable<Pedido> Filtrar(int? usuarioId) =>
        db.Pedidos.Include(p => p.Itens).Where(p => usuarioId == null || p.UsuarioId == usuarioId);
    public Task<List<Pedido>> Listar(int? usuarioId, CancellationToken ct) =>
        Filtrar(usuarioId).AsNoTracking().OrderByDescending(p => p.Id).ToListAsync(ct);
    public Task<Pedido?> Buscar(int id, int? usuarioId, CancellationToken ct) =>
        Filtrar(usuarioId).SingleOrDefaultAsync(p => p.Id == id, ct);
    public async Task Salvar(Pedido pedido, CancellationToken ct)
    {
        if (pedido.Id == 0) db.Pedidos.Add(pedido);
        await db.SaveChangesAsync(ct);
    }
}

public interface IUsuarioRepository
{
    Task<Usuario?> Buscar(string email, CancellationToken ct);
    Task Adicionar(Usuario usuario, CancellationToken ct);
}
public sealed class UsuarioRepository(AppDbContext db) : IUsuarioRepository
{
    public Task<Usuario?> Buscar(string email, CancellationToken ct) =>
        db.Usuarios.SingleOrDefaultAsync(u => u.Email == email, ct);
    public async Task Adicionar(Usuario usuario, CancellationToken ct)
    {
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);
    }
}