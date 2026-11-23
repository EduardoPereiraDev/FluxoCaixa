using FluxoCaixa.Contracts;
using Microsoft.Data.SqlClient;

namespace Consolidacao.Api;

public sealed class ConsolidadoRepository(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("Consolidacao")!;
    public async Task<ConsolidadoResponse?> GetAsync(DateOnly data, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString); await connection.OpenAsync(ct);
        await using var cmd = new SqlCommand("SELECT TotalCreditos, TotalDebitos, Saldo FROM dbo.Consolidados WHERE Data=@Data", connection); cmd.Parameters.AddWithValue("@Data", data.ToDateTime(TimeOnly.MinValue));
        await using var reader = await cmd.ExecuteReaderAsync(ct); if (!await reader.ReadAsync(ct)) return null;
        return new(data, reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2));
    }
    public async Task ApplyAsync(LancamentoEvent item, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString); await connection.OpenAsync(ct); await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        try
        {
            await using (var idempotency = new SqlCommand("INSERT INTO dbo.EventosProcessados(EventId) VALUES(@EventId)", connection, transaction)) { idempotency.Parameters.AddWithValue("@EventId", item.EventId); await idempotency.ExecuteNonQueryAsync(ct); }
            var credit = item.Tipo == TipoLancamento.Credito ? item.Valor : 0m; var debit = item.Tipo == TipoLancamento.Debito ? item.Valor : 0m;
            const string sql = "MERGE dbo.Consolidados AS target USING (SELECT @Data AS Data) AS source ON target.Data=source.Data WHEN MATCHED THEN UPDATE SET TotalCreditos=target.TotalCreditos+@Credito, TotalDebitos=target.TotalDebitos+@Debito, Saldo=target.Saldo+@Credito-@Debito WHEN NOT MATCHED THEN INSERT(Data,TotalCreditos,TotalDebitos,Saldo) VALUES(@Data,@Credito,@Debito,@Credito-@Debito);";
            await using var command = new SqlCommand(sql, connection, transaction); command.Parameters.AddWithValue("@Data", item.Data.Date); command.Parameters.AddWithValue("@Credito", credit); command.Parameters.AddWithValue("@Debito", debit); await command.ExecuteNonQueryAsync(ct); await transaction.CommitAsync(ct);
        }
        catch (SqlException e) when (e.Number is 2601 or 2627) { await transaction.RollbackAsync(ct); }
        catch { await transaction.RollbackAsync(ct); throw; }
    }
}
