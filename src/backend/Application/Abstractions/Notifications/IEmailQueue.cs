using Application.Authentication;

namespace Application.Abstractions.Notifications
{
    // Queues the message and returns at once; delivery happens in the background. A request then
    // takes the same time and gets the same answer whether or not an email goes out, so neither
    // reveals which addresses have an account, and a mail server failure never reaches the client.
    public interface IEmailQueue
    {
        void QueuePasswordResetEmail(string email, PasswordResetToken token);
    }
}
