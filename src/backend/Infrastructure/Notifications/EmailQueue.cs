using System.Threading.Channels;
using Application.Abstractions.Notifications;
using Application.Authentication;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications
{
    internal sealed record QueuedPasswordResetEmail(string To, PasswordResetToken Token);

    // Held in memory: messages still queued when the process stops are lost, and the user asks for a
    // new link. Bounded so a flood of requests can't grow memory without limit.
    internal sealed class EmailQueue(ILogger<EmailQueue> logger) : IEmailQueue
    {
        private readonly Channel<QueuedPasswordResetEmail> _channel = Channel.CreateBounded<QueuedPasswordResetEmail>(
            new BoundedChannelOptions(capacity: 100) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

        public ChannelReader<QueuedPasswordResetEmail> Reader => _channel.Reader;

        public void QueuePasswordResetEmail(string email, PasswordResetToken token)
        {
            if (!_channel.Writer.TryWrite(new QueuedPasswordResetEmail(email, token)))
                logger.EmailQueueFull(email);
        }
    }
}
