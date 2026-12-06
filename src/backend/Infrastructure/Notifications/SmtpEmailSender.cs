using System.Net;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Infrastructure.Notifications
{
    internal sealed class SmtpEmailSender(IOptions<SmtpOptions> smtpOptions, IOptions<FrontendOptions> frontendOptions)
    {
        public async Task SendPasswordResetAsync(QueuedPasswordResetEmail email, CancellationToken cancellationToken)
        {
            var options = smtpOptions.Value;
            var link = PasswordResetLink.Build(frontendOptions.Value.BaseUrl, email.Token);

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
            message.To.Add(MailboxAddress.Parse(email.To));
            message.Subject = "Redefinição de senha do Valenccia";
            message.Body = new BodyBuilder
            {
                TextBody = TextBody(email.To, link),
                HtmlBody = HtmlBody(WebUtility.HtmlEncode(email.To), WebUtility.HtmlEncode(link))
            }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(options.Host, options.Port, options.Security, cancellationToken);

            // A password is required along with a username, which is checked at startup.
            if (!string.IsNullOrEmpty(options.Username))
                await client.AuthenticateAsync(options.Username, options.Password!, cancellationToken);

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
        }

        private static string TextBody(string email, string link) => $"""
            Olá,

            Recebemos um pedido para redefinir a senha da conta {email} no Valenccia.

            Para escolher uma nova senha, abra o link abaixo. Ele vale por {PasswordResetLink.LifetimeHours} horas e só pode ser usado uma vez.

            {link}

            Se você não fez esse pedido, ignore este e-mail. Sua senha atual continua valendo.
            """;

        private static string HtmlBody(string email, string link) => $"""
            <!doctype html>
            <html lang="pt-BR">
            <body style="margin:0;padding:24px;background:#f4f4f5;font-family:Arial,Helvetica,sans-serif;color:#18181b;line-height:1.5;">
              <div style="max-width:480px;margin:0 auto;background:#ffffff;border-radius:8px;padding:32px;">
                <p style="margin:0 0 24px;font-size:13px;font-weight:bold;letter-spacing:2px;color:#075985;">VALENCCIA</p>
                <p>Olá,</p>
                <p>Recebemos um pedido para redefinir a senha da conta <strong>{email}</strong> no Valenccia.</p>
                <p style="margin:24px 0;">
                  <a href="{link}" style="display:inline-block;padding:12px 20px;background:#075985;color:#ffffff;text-decoration:none;border-radius:6px;font-weight:bold;">Escolher nova senha</a>
                </p>
                <p style="font-size:14px;color:#52525b;">O link vale por {PasswordResetLink.LifetimeHours} horas e só pode ser usado uma vez. Se o botão não funcionar, copie este endereço no navegador:<br><span style="word-break:break-all;">{link}</span></p>
                <p style="font-size:14px;color:#52525b;">Se você não fez esse pedido, ignore este e-mail. Sua senha atual continua valendo.</p>
              </div>
            </body>
            </html>
            """;
    }
}
