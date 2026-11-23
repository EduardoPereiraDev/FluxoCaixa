using FluxoCaixa.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Lancamentos.Api;

[ApiController, Route("api/lancamentos")]
public sealed class LancamentosController(LancamentoRepository repository) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<LancamentoResponse>> Create(CriarLancamentoRequest request, CancellationToken ct) => Created("", await repository.CreateAsync(request, ct));

    [HttpGet]
    public Task<IReadOnlyList<LancamentoResponse>> Get([FromQuery] DateTime? inicio, [FromQuery] DateTime? fim, CancellationToken ct) => repository.GetAsync(inicio, fim, ct);
}
