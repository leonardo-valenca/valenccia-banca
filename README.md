# Valenccia

[![CI](https://github.com/leonardo-valenca/valenccia-banca/actions/workflows/ci.yml/badge.svg)](https://github.com/leonardo-valenca/valenccia-banca/actions/workflows/ci.yml)

Sistema de gestão (ERP) oferecido como serviço (SaaS) para pequenas lojas de vestuário. Várias lojas compartilham a mesma instância da aplicação, e cada uma enxerga apenas os próprios dados.

O projeto foi desenvolvido como Trabalho de Conclusão de Curso do Bacharelado em Sistemas de Informação.

A versão publicada está em [app.valenccia.com](https://app.valenccia.com). Não há cadastro público: o acesso é feito com os usuários criados para cada loja.

## Funcionalidades

- Cadastro de produtos por grade de cores e tamanhos, com um SKU por variante.
- Estoque por variante, com entradas, ajustes justificados e histórico de movimentações.
- Importação de produtos por planilha CSV, com prévia que aponta os erros linha a linha e não grava nada até a confirmação.
- Vendas presenciais com baixa de estoque, protegidas contra a venda simultânea da última peça, e cancelamento de venda lançada por engano.
- Cadastro de clientes com histórico de compras, preferência de contato comercial e consulta de clientes sem compras há um período escolhido.
- Visão geral com o resumo de vendas e de estoque e alerta de estoque baixo.
- Dois perfis de acesso: Administrador e Atendente.

## Tecnologias

| Camada       | Tecnologias                                                                                     |
| ------------ | ----------------------------------------------------------------------------------------------- |
| Backend      | .NET 10, ASP.NET Core Minimal APIs, Mediator, FluentValidation                                  |
| Persistência | Entity Framework Core 10, SQL Server                                                            |
| Autenticação | ASP.NET Core Identity, token JWT e token de renovação em cookies HttpOnly, proteção contra CSRF |
| Frontend     | Angular 22, PrimeNG 22, Tailwind CSS 4                                                          |
| Testes       | xUnit, NSubstitute e Testcontainers no backend; Vitest no frontend                              |

## Estrutura

```
src/backend/
  Domain/            entidades e regras de negócio, sem dependências externas
  Application/       casos de uso, validações e interfaces de persistência
  Infrastructure/    EF Core, Identity, JWT, leitura de CSV e migrações
  Api/               endpoints, sessão em cookies, CSRF e configuração da aplicação
  tests/             Domain.Tests, Application.Tests e Api.IntegrationTests
src/frontend/        aplicação Angular
```

## Como executar localmente

### Requisitos

- [.NET SDK](https://dotnet.microsoft.com/download) 10.0.400 ou mais recente
- [Node.js](https://nodejs.org/) 24.15 ou mais recente (ou 22.22.3 ou mais recente)
- SQL Server, instalado na máquina ou em um _container_ Docker
- [Docker](https://www.docker.com/), para os testes de integração

### 1. Banco de dados

Se não tiver o SQL Server instalado, suba um _container_ com ele. Troque a senha por uma sua, com letras maiúsculas e minúsculas, números e símbolos:

```bash
docker run -d --name valenccia-sql -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=<sua senha>" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

### 2. API

O repositório não guarda nenhum segredo. A connection string e a chave de assinatura dos tokens ficam nos _user secrets_ do .NET, na sua máquina:

```bash
cd src/backend/Api
dotnet user-secrets set "ConnectionStrings:Database" "Server=localhost,1433;Database=Valenccia;User ID=sa;Password=<sua senha>;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:SigningKeys:0:Key" "$(openssl rand -base64 32)"
```

Com o SQL Server instalado no Windows, a connection string pode usar a autenticação do Windows: `Server=localhost;Database=Valenccia;Integrated Security=True;TrustServerCertificate=True`.

No PowerShell, sem o `openssl`, gere a chave assim:

```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Jwt:SigningKeys:0:Key" ([Convert]::ToBase64String($bytes))
```

Depois, confie no certificado de desenvolvimento e inicie a API:

```bash
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

A API aplica as migrações pendentes ao iniciar e fica em `https://localhost:7089`. Em desenvolvimento, a documentação dos endpoints fica em `https://localhost:7089/scalar/v1`.

### 3. Primeira loja

Não existe cadastro público. Cada loja e o seu primeiro administrador são criados por um comando no servidor:

```bash
cd src/backend
dotnet run --project Api -- provision-store --store-name "Loja Exemplo" --admin-name "Maria Silva" --admin-email maria@exemplo.com
```

O comando pede a senha do administrador sem exibi-la. Depois de entrar, o administrador cria os demais usuários da loja na tela Usuários.

### 4. Frontend

```bash
cd src/frontend
npm install
npm start
```

A aplicação abre em `http://localhost:4200` e encaminha as chamadas a `/api` para `https://localhost:7089`. Assim o navegador vê uma única origem, e os cookies de autenticação funcionam.

Sem uma chave de licença do PrimeUI, o PrimeNG mostra um aviso de licença no canto da tela. Quem tiver a chave pode passá-la ao iniciar: `npm start -- --define "PRIMEUI_LICENSE='<chave>'"`.

### E-mail de redefinição de senha

O único e-mail que a API envia é o link de redefinição de senha. Em desenvolvimento, a API funciona sem servidor de e-mail: o pedido de redefinição só registra no log que nenhum e-mail foi enviado.

Para testar o fluxo completo sem enviar e-mails de verdade, use o [Mailpit](https://mailpit.axllent.org/), que guarda as mensagens recebidas:

```bash
docker run -d --name mailpit -p 1025:1025 -p 8025:8025 axllent/mailpit
cd src/backend/Api
dotnet user-secrets set "Smtp:Host" "localhost"
dotnet user-secrets set "Smtp:Port" "1025"
dotnet user-secrets set "Smtp:Security" "None"
dotnet user-secrets set "Smtp:FromAddress" "nao-responda@valenccia.test"
```

As mensagens aparecem em `http://localhost:8025`.

Fora do ambiente de desenvolvimento, a API só inicia com o SMTP configurado: `Smtp:Host`, `Smtp:Username`, `Smtp:Password`, `Smtp:FromAddress` e `Frontend:BaseUrl`, que é o endereço usado para montar o link. `Smtp:Port` e `Smtp:Security` já vêm com os valores `465` e `SslOnConnect`; para usar a porta 587, informe `StartTls`.

## Testes e verificações

```bash
cd src/backend
dotnet test Valenccia.slnx                         # os testes de integração precisam do Docker em execução
dotnet format Valenccia.slnx --verify-no-changes

cd src/frontend
npx ng test --watch=false
npm run format:check
```

Os testes de integração sobem um SQL Server real em _container_ e chamam a API pelas mesmas rotas usadas pela interface. Entre eles estão a venda simultânea da última peça, ajustes simultâneos de estoque, o isolamento entre lojas, a prévia da importação e as permissões de cada perfil.

O GitHub Actions roda essas verificações a cada envio para a `main` e em cada _pull request_. Ele também procura pacotes com vulnerabilidades conhecidas, confere se as migrações correspondem ao modelo de dados e faz uma varredura de segredos no repositório.

## Publicação

A versão em produção usa a Vercel para o frontend, o Azure App Service para a API e o Azure SQL Database para o banco. A publicação depende apenas de configurações de ambiente: connection string, chaves JWT, SMTP e o endereço do frontend, informados como configurações da aplicação no provedor, sem nenhum segredo no repositório.
