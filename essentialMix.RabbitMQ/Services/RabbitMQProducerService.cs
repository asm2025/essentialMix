using System;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using MessagePack;
using Microsoft.Extensions.Logging;

namespace essentialMix.RabbitMQ.Services;

public sealed class RabbitMQProducerService(
	[NotNull] IConnectionFactory factory,
	[NotNull] ProduceSettings settings,
	[NotNull] ILogger<RabbitMQProducerService> logger)
	: Producer(factory, settings, logger)
{
	private static readonly Lazy<MessagePackSerializerOptions> __messagePackSerializerOptions = new Lazy<MessagePackSerializerOptions>(() => new MessagePackSerializerOptions(
		MessagePackFormatterFactory.Default.WithTypeless(TypelessTypeLoader.Create(static _ => null), omitAssemblyVersion: true)), LazyThreadSafetyMode.PublicationOnly);

	/// <inheritdoc />
	protected override Task<byte[]> SerializeAsync<T>(T item, CancellationToken token)
	{
		if (token.IsCancellationRequested) return Task.FromCanceled<byte[]>(token);
		return item is null
					? Task.FromResult<byte[]>(null)
					: Task.FromResult(MessagePackSerializer.Serialize<object>(item, __messagePackSerializerOptions.Value));
	}
}