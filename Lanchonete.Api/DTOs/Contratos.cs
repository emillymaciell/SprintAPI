using System.ComponentModel.DataAnnotations;
using Lanchonete.Api.Models;

namespace Lanchonete.Api.DTOs;

public sealed record ProdutoEntrada(
    [Required, StringLength(100, MinimumLength = 3)] string Nome,
    [EnumDataType(typeof(Categoria))] Categoria Categoria,
    [Range(typeof(decimal), "0.01", "99999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Preco);
public sealed record ProdutoSaida(int Id, string Nome, Categoria Categoria, decimal Preco, bool Ativo);

public sealed record ItemEntrada([Range(1, int.MaxValue)] int ProdutoId, [Range(1, 50)] int Quantidade);
public sealed record PedidoEntrada([Required, MinLength(1), MaxLength(30)] List<ItemEntrada> Itens);
public sealed record SituacaoEntrada([EnumDataType(typeof(Situacao))] Situacao Situacao);
public sealed record ItemSaida(int ProdutoId, string Nome, int Quantidade, decimal PrecoUnitario, decimal Subtotal);
public sealed record PedidoSaida(int Id, DateTime CriadoEm, Situacao Situacao, decimal Total, IReadOnlyList<ItemSaida> Itens);

public sealed record Credenciais([Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Senha);
public sealed record TokenSaida(string Token, string Perfil, int ExpiraEmMinutos);
