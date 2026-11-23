using System.Data;
using System.Text.Json;
using FluxoCaixa.Contracts;
using Microsoft.Data.SqlClient;

namespace Lancamentos.Api;

public sealed class LancamentoRepository(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("Lancamentos")!;

    public async Task<LancamentoResponse> CreateAsync(CriarLancamentoRequest request, CancellationToken ct)
    {
        if (request.Valor <= 0 || string.IsNullOrWhiteSpace(request.Descricao))
            throw new ArgumentException("Valor deve ser positivo e a descrição é obrigatória.");

        var id = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var item = new LancamentoResponse(id, request.Data.Date, request.Tipo, request.Valor, request.Descricao.Trim());
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        try
        {
            const string insert = "INSERT INTO dbo.Lancamentos(Id, Data, Tipo, Valor, Descricao) VALUES (@Id,@Data,@Tipo,@Valor,@Descricao);";
            await ExecuteAsync(connection, transaction, insert, item, ct);
            var payload = JsonSerializer.Serialize(new LancamentoEvent(eventId, item.Id, item.Data, item.Tipo, item.Valor, item.Descricao));
            const string outbox = "INSERT INTO dbo.Outbox(Id, Tipo, Payload) VALUES (@Id,@Tipo,@Payload);";
            await ExecuteAsync(connection, transaction, outbox, new { Id = eventId, Tipo = "LancamentoCriado", Payload = payload }, ct);
            await transaction.CommitAsync(ct);
            return item;
        }
        catch { await transaction.RollbackAsync(ct); throw; }
    }

    public async Task<IReadOnlyList<LancamentoResponse>> GetAsync(DateTime? inicio, DateTime? fim, CancellationToken ct)
    {
        const string sql = "SELECT Id, Data, Tipo, Valor, Descricao FROM dbo.Lancamentos WHERE (@Inicio IS NULL OR Data >= @Inicio) AND (@Fim IS NULL OR Data < DATEADD(day,1,@Fim)) ORDER BY Data, Id;";
        var result = new List<LancamentoResponse>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Inicio", (object?)inicio?.Date ?? DBNull.Value);
        command.Parameters.AddWithValue("@Fim", (object?)fim?.Date ?? DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) result.Add(new(reader.GetGuid(0), reader.GetDateTime(1), (TipoLancamento)reader.GetByte(2), reader.GetDecimal(3), reader.GetString(4)));
        return result;
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql, object model, CancellationToken ct)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        foreach (var property in model.GetType().GetProperties()) command.Parameters.AddWithValue("@" + property.Name, property.GetValue(model) ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(ct);
    }
}
