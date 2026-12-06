using System.Text;
using Application.Stores.Commands;
using Mediator;

namespace Api.Provisioning
{
    // Creates a store and its first administrator from the server's command line. This is the only
    // way to create a store: the application has no public sign up.
    internal static class ProvisionStoreCommandLine
    {
        private const string Verb = "provision-store";
        private const string StoreNameOption = "--store-name";
        private const string AdministratorNameOption = "--admin-name";
        private const string AdministratorEmailOption = "--admin-email";

        private const string Usage = $"""
            Uso: dotnet Api.dll {Verb} {StoreNameOption} "<nome da loja>" {AdministratorNameOption} "<nome>" {AdministratorEmailOption} <e-mail>

            A senha do administrador é pedida no terminal. Quando a entrada padrão é redirecionada,
            a primeira linha recebida é usada como senha.
            """;

        public static bool IsInvocation(string[] args) => args.Length > 0 && args[0] == Verb;

        public static async Task<int> RunAsync(IServiceProvider services, string[] args)
        {
            var options = ParseOptions(args.Skip(1).ToArray());
            if (!options.TryGetValue(StoreNameOption, out var storeName) ||
                !options.TryGetValue(AdministratorNameOption, out var administratorName) ||
                !options.TryGetValue(AdministratorEmailOption, out var administratorEmail))
            {
                Console.Error.WriteLine(Usage);
                return 2;
            }

            var password = ReadPassword();
            if (password is null)
                return 1;

            using var scope = services.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var result = await mediator.Send(new ProvisionStoreCommand(storeName, administratorName, administratorEmail, password));
            if (result.IsFailure)
            {
                Console.Error.WriteLine($"Não foi possível criar a loja: {result.Error.Message}");
                return 1;
            }

            Console.WriteLine($"Loja \"{storeName}\" criada. O administrador já pode entrar com {administratorEmail}.");
            return 0;
        }

        // Anything that isn't one of the three options is left alone, since the host also reads
        // configuration overrides from the same arguments.
        private static Dictionary<string, string> ParseOptions(string[] args)
        {
            var known = new[] { StoreNameOption, AdministratorNameOption, AdministratorEmailOption };
            var options = new Dictionary<string, string>();

            for (var i = 0; i < args.Length - 1; i++)
            {
                if (known.Contains(args[i]))
                    options[args[i]] = args[++i];
            }

            return options;
        }

        private static string? ReadPassword()
        {
            if (Console.IsInputRedirected)
                return Console.ReadLine();

            var password = ReadMasked("Senha do administrador: ");
            var confirmation = ReadMasked("Confirme a senha: ");

            if (password == confirmation)
                return password;

            Console.Error.WriteLine("As senhas não coincidem.");
            return null;
        }

        private static string ReadMasked(string prompt)
        {
            Console.Write(prompt);
            var value = new StringBuilder();

            while (true)
            {
                var key = Console.ReadKey(intercept: true);

                if (key.Key == ConsoleKey.Enter)
                    break;

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (value.Length > 0)
                        value.Length--;
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    value.Append(key.KeyChar);
                }
            }

            Console.WriteLine();
            return value.ToString();
        }
    }
}
