using FluxoCaixa.Contracts;

namespace FluxoCaixa.Tests;

public sealed class LancamentoTests
{
    [Fact]
    public void Credito_e_debito_calculam_saldo_corretamente()
    {
        var credito = new LancamentoEvent(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today, TipoLancamento.Credito, 150, "Venda");
        var debito = new LancamentoEvent(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today, TipoLancamento.Debito, 40, "Despesa");
        var saldo = (credito.Tipo == TipoLancamento.Credito ? credito.Valor : -credito.Valor) + (debito.Tipo == TipoLancamento.Credito ? debito.Valor : -debito.Valor);
        Assert.Equal(110, saldo);
    }
}
