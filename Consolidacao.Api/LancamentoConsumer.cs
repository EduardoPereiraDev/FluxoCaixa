using System.Text;
using System.Text.Json;
using FluxoCaixa.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Consolidacao.Api;

public sealed class LancamentoConsumer(IConfiguration configuration, IServiceProvider services, ILogger<LancamentoConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { Uri = new Uri(configuration.GetConnectionString("RabbitMQ")!) }; using var connection = factory.CreateConnection(); using var channel = connection.CreateModel();
        channel.ExchangeDeclare("fluxo-caixa", ExchangeType.Direct, durable: true); channel.QueueDeclare("consolidacao.lancamentos", durable: true, exclusive: false, autoDelete: false); channel.QueueBind("consolidacao.lancamentos", "fluxo-caixa", "lancamento-criado"); channel.BasicQos(0, 20, false);
        var consumer = new EventingBasicConsumer(channel); consumer.Received += (_, args) => { try { var item = JsonSerializer.Deserialize<LancamentoEvent>(Encoding.UTF8.GetString(args.Body.ToArray()))!; using var scope = services.CreateScope(); scope.ServiceProvider.GetRequiredService<ConsolidadoRepository>().ApplyAsync(item, stoppingToken).GetAwaiter().GetResult(); channel.BasicAck(args.DeliveryTag, false); } catch (Exception e) { logger.LogError(e, "Falha ao processar evento"); channel.BasicNack(args.DeliveryTag, false, true); } }; channel.BasicConsume("consolidacao.lancamentos", false, consumer); await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
