using Lanchonete.Api.DTOs;
using Lanchonete.Api.Models;
using Lanchonete.Api.Repositories;

namespace Lanchonete.Api.Services;

public sealed class RegraException(int status, string mensagem) : Exception(mensagem)
{
    public int Status { get; } = status;
}

public sealed class ProdutoService(IProdutoRepository repo)
{
    public async Task<IEnumerable<ProdutoSaida>> Listar(bool inativos, CancellationToken ct) =>
        (await repo.Listar(inativos, ct)).Select(Mapear);

    public async Task<ProdutoSaida> Buscar(int id, bool inativos, CancellationToken ct)
    {
        var produto = await Obter(id, ct);
        if (!produto.Ativo && !inativos) throw NaoEncontrado();
        return Mapear(produto);
    }

    public async Task<ProdutoSaida> Salvar(int? id, ProdutoEntrada dto, CancellationToken ct)
    {
        var produto = id is int numero ? await Obter(numero, ct) : new Produto();
        var nome = dto.Nome.Trim();
        if (nome.Length < 3) throw new RegraException(400, "Informe um nome com pelo menos 3 caracteres.");
        if (dto.Preco != decimal.Round(dto.Preco, 2))
            throw new RegraException(400, "O preço deve ter no máximo duas casas decimais.");
        produto.Nome = nome;
        produto.Categoria = dto.Categoria;
        produto.Preco = dto.Preco;
        await repo.Salvar(produto, ct);
        return Mapear(produto);
    }

    public async Task Remover(int id, CancellationToken ct)
    {
        var produto = await Obter(id, ct);
        produto.Ativo = false;
        await repo.Salvar(produto, ct);
    }

    private async Task<Produto> Obter(int id, CancellationToken ct) => await repo.Buscar(id, ct) ?? throw NaoEncontrado();
    private static RegraException NaoEncontrado() => new(404, "Produto não encontrado.");
    private static ProdutoSaida Mapear(Produto p) => new(p.Id, p.Nome, p.Categoria, p.Preco, p.Ativo);
}

public sealed class PedidoService(IPedidoRepository pedidos, IProdutoRepository produtos)
{
    public async Task<IEnumerable<PedidoSaida>> Listar(int? usuario, CancellationToken ct) =>
        (await pedidos.Listar(usuario, ct)).Select(Mapear);
    public async Task<PedidoSaida> Buscar(int id, int? usuario, CancellationToken ct) =>
        Mapear(await Obter(id, usuario, ct));

    public async Task<PedidoSaida> Salvar(int? id, int usuario, bool admin, PedidoEntrada dto, CancellationToken ct)
    {
        var pedido = id is int numero ? await Obter(numero, admin ? null : usuario, ct) : new Pedido { UsuarioId = usuario };
        ExigirRecebido(pedido);
        if (dto.Itens.Any(i => i is null))
            throw new RegraException(400, "A lista de itens não pode conter valores nulos.");
        var quantidades = dto.Itens.GroupBy(i => i.ProdutoId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantidade));
        if (quantidades.Values.Any(q => q > 50)) throw new RegraException(400, "O limite é 50 unidades por produto.");
        var disponiveis = await produtos.BuscarAtivos(quantidades.Keys.ToArray(), ct);
        if (disponiveis.Count != quantidades.Count) throw new RegraException(400, "Há produto inexistente ou indisponível no pedido.");
        pedido.Itens.Clear();
        pedido.Itens.AddRange(disponiveis.OrderBy(p => p.Id).Select(p => new ItemPedido
        {
            ProdutoId = p.Id, NomeProduto = p.Nome, PrecoUnitario = p.Preco, Quantidade = quantidades[p.Id]
        }));
        pedido.Total = pedido.Itens.Sum(i => i.Quantidade * i.PrecoUnitario);
        await pedidos.Salvar(pedido, ct);
        return Mapear(pedido);
    }

    public async Task<PedidoSaida> AlterarSituacao(int id, Situacao situacao, CancellationToken ct)
    {
        var pedido = await Obter(id, null, ct);
        if (pedido.Situacao != situacao)
        {
            ExigirRecebido(pedido);
            pedido.Situacao = situacao;
            await pedidos.Salvar(pedido, ct);
        }
        return Mapear(pedido);
    }

    public async Task Cancelar(int id, int? usuario, CancellationToken ct)
    {
        var pedido = await Obter(id, usuario, ct);
        if (pedido.Situacao == Situacao.Cancelado) return;
        ExigirRecebido(pedido);
        pedido.Situacao = Situacao.Cancelado;
        await pedidos.Salvar(pedido, ct);
    }

    private async Task<Pedido> Obter(int id, int? usuario, CancellationToken ct) =>
        await pedidos.Buscar(id, usuario, ct) ?? throw new RegraException(404, "Pedido não encontrado.");
    private static void ExigirRecebido(Pedido p)
    {
        if (p.Situacao != Situacao.Recebido) throw new RegraException(409, "Somente pedidos recebidos podem ser alterados ou cancelados.");
    }
    private static PedidoSaida Mapear(Pedido p) => new(p.Id, DateTime.SpecifyKind(p.CriadoEm, DateTimeKind.Utc),
        p.Situacao, p.Total, p.Itens.OrderBy(i => i.ProdutoId)
            .Select(i => new ItemSaida(i.ProdutoId, i.NomeProduto, i.Quantidade, i.PrecoUnitario, i.PrecoUnitario * i.Quantidade)).ToList());
}