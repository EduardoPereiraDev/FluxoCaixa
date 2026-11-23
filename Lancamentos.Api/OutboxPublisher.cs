using System.Text;
using FluxoCaixa.Contracts;
using Microsoft.Data.SqlClient;
using RabbitMQ.Client;

namespace Lancamentos.Api;

public sealed class OutboxPublisher(IConfiguration configuration, ILogger<OutboxPublisher> logger) : BackgroundService
{
    private readonly string _sql = configuration.GetConnectionString("Lancamentos")!;
    private readonly string _rabbit = configuration.GetConnectionString("RabbitMQ")!;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await PublishPending(stoppingToken); } catch (Exception e) { logger.LogWarning(e, "Falha ao publicar outbox"); }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
    private async Task PublishPending(CancellationToken ct)
    {
        await using var sql = new SqlConnection(_sql); await sql.OpenAsync(ct);
        await using var cmd = new SqlCommand("SELECT TOP 50 Id, Payload FROM dbo.Outbox WHERE PublicadoEm IS NULL ORDER BY CriadoEm", sql);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var messages = new List<(Guid, string)>(); while (await reader.ReadAsync(ct)) messages.Add((reader.GetGuid(0), reader.GetString(1)));
        if (messages.Count == 0) return;
        var factory = new ConnectionFactory { Uri = new Uri(_rabbit) }; using var rabbit = factory.CreateConnection(); using var channel = rabbit.CreateModel();
        channel.ExchangeDeclare("fluxo-caixa", ExchangeType.Direct, durable: true); channel.QueueDeclare("consolidacao.lancamentos", durable: true, exclusive: false, autoDelete: false); channel.QueueBind("consolidacao.lancamentos", "fluxo-caixa", "lancamento-criado");
        foreach (var message in messages) { channel.BasicPublish("fluxo-caixa", "lancamento-criado", null, Encoding.UTF8.GetBytes(message.Item2)); await using var mark = new SqlCommand("UPDATE dbo.Outbox SET PublicadoEm=SYSUTCDATETIME() WHERE Id=@Id", sql); mark.Parameters.AddWithValue("@Id", message.Item1); await mark.ExecuteNonQueryAsync(ct); }
    }
}
