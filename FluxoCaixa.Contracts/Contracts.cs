using System.Text.Json.Serialization;

namespace FluxoCaixa.Contracts;

public enum TipoLancamento { Credito, Debito }

public sealed record CriarLancamentoRequest(DateTime Data, TipoLancamento Tipo, decimal Valor, string Descricao);
public sealed record LancamentoResponse(Guid Id, DateTime Data, TipoLancamento Tipo, decimal Valor, string Descricao);
public sealed record LancamentoEvent(Guid EventId, Guid LancamentoId, DateTime Data, TipoLancamento Tipo, decimal Valor, string Descricao);
public sealed record ConsolidadoResponse(DateOnly Data, decimal TotalCreditos, decimal TotalDebitos, decimal Saldo);

