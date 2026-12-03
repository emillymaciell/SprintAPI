namespace Lanchonete.Api.Models;

public enum Categoria { Lanche = 1, Bebida = 2 }
public enum Situacao { Recebido = 1, Concluido = 2, Cancelado = 3 }

public sealed class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public Categoria Categoria { get; set; }
    public decimal Preco { get; set; }
    public bool Ativo { get; set; } = true;
}

public sealed class Usuario
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string SenhaHash { get; set; } = "";
    public string Perfil { get; set; } = "Cliente";
}

public sealed class Pedido
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public Situacao Situacao { get; set; } = Situacao.Recebido;
    public decimal Total { get; set; }
    public List<ItemPedido> Itens { get; set; } = [];
}

public sealed class ItemPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int ProdutoId { get; set; }
    public string NomeProduto { get; set; } = "";
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
}