using System.Collections.Concurrent;
using Application.Abstractions.Notifications;
using Application.Authentication;

namespace Api.IntegrationTests;

// Keeps the reset token a real email would carry, so a test can follow the link.
public sealed class CapturingEmailQueue : IEmailQueue
{
    private readonly ConcurrentQueue<(string Email, PasswordResetToken Token)> _queued = new();

    public void QueuePasswordResetEmail(string email, PasswordResetToken token) => _queued.Enqueue((email, token));

    public PasswordResetToken? LastTokenFor(string email) =>
        _queued.LastOrDefault(message => IsFor(message.Email, email)).Token;

    public int CountFor(string email) => _queued.Count(message => IsFor(message.Email, email));

    private static bool IsFor(string queuedEmail, string email) =>
        string.Equals(queuedEmail, email, StringComparison.OrdinalIgnoreCase);
}
