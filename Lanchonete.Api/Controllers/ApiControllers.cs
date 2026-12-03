using System.IdentityModel.Tokens.Jwt;
using Lanchonete.Api.DTOs;
using Lanchonete.Api.Security;
using Lanchonete.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lanchonete.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("registrar"), AllowAnonymous, ProducesResponseType(201), ProducesResponseType(409)]
    public async Task<IActionResult> Registrar(Credenciais dto, CancellationToken ct)
    {
        await auth.Registrar(dto, ct);
        return StatusCode(201, new { mensagem = "Cadastro criado. Entre com suas credenciais." });
    }

    [HttpPost("login"), AllowAnonymous, ProducesResponseType(401)]
    public Task<TokenSaida> Login(Credenciais dto, CancellationToken ct) => auth.Login(dto, ct);
}

[ApiController, Route("api/produtos")]
public sealed class ProdutosController(ProdutoService produtos) : ControllerBase
{
    private bool Admin => User.IsInRole("Administrador");
    [HttpGet, AllowAnonymous]
    public Task<IEnumerable<ProdutoSaida>> Listar([FromQuery] bool incluirInativos, CancellationToken ct) =>
        produtos.Listar(incluirInativos && Admin, ct);
    [HttpGet("{id:int}"), AllowAnonymous, ProducesResponseType(404)]
    public Task<ProdutoSaida> Buscar(int id, CancellationToken ct) => produtos.Buscar(id, Admin, ct);

    [HttpPost, Authorize(Roles = "Administrador"), ProducesResponseType<ProdutoSaida>(201)]
    public async Task<ActionResult<ProdutoSaida>> Criar(ProdutoEntrada dto, CancellationToken ct)
    {
        var produto = await produtos.Salvar(null, dto, ct);
        return CreatedAtAction(nameof(Buscar), new { id = produto.Id }, produto);
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Administrador"), ProducesResponseType(404)]
    public Task<ProdutoSaida> Editar(int id, ProdutoEntrada dto, CancellationToken ct) => produtos.Salvar(id, dto, ct);

    [HttpDelete("{id:int}"), Authorize(Roles = "Administrador"), ProducesResponseType(204), ProducesResponseType(404)]
    public async Task<IActionResult> Remover(int id, CancellationToken ct)
    {
        await produtos.Remover(id, ct);
        return NoContent();
    }
}

[ApiController, Authorize, Route("api/pedidos")]
public sealed class PedidosController(PedidoService pedidos) : ControllerBase
{
    private int UsuarioId => int.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);
    private bool Admin => User.IsInRole("Administrador");
    private int? Restricao => Admin ? null : UsuarioId;

    [HttpGet] public Task<IEnumerable<PedidoSaida>> Listar(CancellationToken ct) => pedidos.Listar(Restricao, ct);
    [HttpGet("{id:int}"), ProducesResponseType(404)]
    public Task<PedidoSaida> Buscar(int id, CancellationToken ct) => pedidos.Buscar(id, Restricao, ct);
    [HttpPost, ProducesResponseType<PedidoSaida>(201)]
    public async Task<ActionResult<PedidoSaida>> Criar(PedidoEntrada dto, CancellationToken ct)
    {
        var pedido = await pedidos.Salvar(null, UsuarioId, Admin, dto, ct);
        return CreatedAtAction(nameof(Buscar), new { id = pedido.Id }, pedido);
    }

    [HttpPut("{id:int}"), ProducesResponseType(404), ProducesResponseType(409)]
    public Task<PedidoSaida> Editar(int id, PedidoEntrada dto, CancellationToken ct) => pedidos.Salvar(id, UsuarioId, Admin, dto, ct);
    [HttpPut("{id:int}/situacao"), Authorize(Roles = "Administrador"), ProducesResponseType(404), ProducesResponseType(409)]
    public Task<PedidoSaida> Situacao(int id, SituacaoEntrada dto, CancellationToken ct) => pedidos.AlterarSituacao(id, dto.Situacao, ct);
    [HttpDelete("{id:int}"), ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Cancelar(int id, CancellationToken ct)
    {
        await pedidos.Cancelar(id, Restricao, ct);
        return NoContent();
    }
}