using FluxoCaixa.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Consolidacao.Api;

[ApiController, Route("api/consolidacao")]
public sealed class ConsolidadoController(ConsolidadoRepository repository) : ControllerBase
{
    [HttpGet("{data}")]
    public async Task<ActionResult<ConsolidadoResponse>> Get(DateOnly data, CancellationToken ct) => await repository.GetAsync(data, ct) is { } result ? Ok(result) : NotFound();
}
