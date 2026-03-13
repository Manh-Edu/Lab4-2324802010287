using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Common.Events;
using Common.Options;
using Common.Topology;
using E.Domain.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace E.Infrastructure.Messaging
{
    public sealed class RabbitMqOrderEventPublisher : IOrderEventPublisher
    {
        private readonly IModel _channel;
        private readonly RabbitMqOptions _opt;

        public RabbitMqOrderEventPublisher(IModel channel, IOptions<RabbitMqOptions> opt)
        {
            _channel = channel;
            _opt = opt.Value;
            RabbitTopology.EnsureAll(_channel, _opt);
        }

        public Task PublishOrderPlacedAsync(OrderPlacedEvent evt, string? correlationId = null)
        {
            evt.CorrelationId = correlationId ?? evt.CorrelationId;

            var body = JsonSerializer.SerializeToUtf8Bytes(evt);

            var props = _channel.CreateBasicProperties();
            props.Persistent = true;
            props.CorrelationId = evt.CorrelationId;

            _channel.BasicPublish(_opt.ExchangeName, "order.placed", true, props, body);

            return Task.CompletedTask;
        }
    }
}
