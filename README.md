# Desbravadores — API de gamificação

[![CI](https://github.com/CesarOncala/Desbravadores/actions/workflows/ci.yml/badge.svg)](https://github.com/CesarOncala/Desbravadores/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
[![Licença: MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-green)](LICENSE)

API REST em ASP.NET Core (.NET 10) com Entity Framework Core, SQL Server e autenticação JWT para gerenciar um clube de Desbravadores: membros, unidades e atividades, com pontuação e nível por usuário.

É o back-end do meu TCC. O aplicativo mobile (React Native/Expo) que consome esta API fica em outro repositório: **[CesarOncala/TCCDBV](https://github.com/CesarOncala/TCCDBV)**.

> 🇺🇸 English version below.

## Funcionalidades

- **Usuários** (`/api/Usuario`, com o alias `/api/Users` usado pelo app): cadastro (`register`) e login (`authenticate`), que devolve um JWT válido por 8 horas. O líder lista líderes e desbravadores (geral ou por unidade), atualiza nome, ano de nascimento, pontuação e nível, e promove ou rebaixa usuários.
- **Perfis**: `Lider` e `Desbravador`, aplicados com `[Authorize(Roles = ...)]`.
- **Unidades** (`/api/Unidade`, somente líder): criar, listar (com membros), editar e excluir. Impede nomes repetidos e que um membro esteja em duas unidades. Ao excluir, os membros são desvinculados e as atividades da unidade são removidas.
- **Atividades** (`/api/Atividade`): o líder cria atividades (título único) para uma unidade e seus desbravadores. O desbravador participante envia o relatório, e o líder da unidade revisa e finaliza a atividade.
- Erros no formato **ProblemDetails** (RFC 9457), health check em **`/health`** e Swagger UI com suporte a token Bearer (em Development).

### Pontuação (`Score`) e nível (`Nivel`)

Os dois campos fazem parte do modelo e do JWT, mas **a API não os calcula automaticamente**: o líder os atribui manualmente na tela de Desbravadores do app (estrela/fantasma para a pontuação, classes concluídas para o nível), via `PUT /api/Usuario`. A API valida os valores (pontuação ≥ 0, nível de 0 a 6, que são as seis classes exibidas no app). O token carrega os valores do momento do login.

## Segurança

- **Senhas com hash**: as senhas são protegidas com o `PasswordHasher<T>` do ASP.NET Core Identity (PBKDF2-HMAC-SHA512 com salt e 100 mil iterações) e nunca saem em nenhuma resposta. As respostas usam DTOs, não as entidades.
- **Migração de senhas antigas**: a migration `HashPasswords` renomeia a coluna `password` para `PasswordHash` e marca as senhas antigas, que estavam em texto puro, com o prefixo `legacy:`. No próximo login bem-sucedido, cada uma é comparada em tempo constante e substituída por um hash.
- **Regras de perfil**:
  - O cadastro (`register`) **sempre cria um Desbravador**. O campo `role` só é respeitado quando quem chama é um **Líder autenticado**.
  - Só um Líder pode promover ou rebaixar usuários (`PUT /api/Usuario/{id}/role`), e nunca a si mesmo.
  - Listagens e edição de usuários, unidades e criação de atividades são exclusivas do Líder. Na atividade, só os participantes enviam relatório, e só o líder da unidade a finaliza.
  - Todo endpoint exige token, exceto `register`, `authenticate` e `/health`.
- **Primeiro líder**: como o cadastro nunca cria líderes, um banco vazio precisa de um. Configure `BootstrapLider:Name`, `BootstrapLider:Email` e `BootstrapLider:Password` (por user-secrets ou variáveis de ambiente) e a API cria esse líder ao iniciar, se ainda não existir nenhum. Uma conta já existente com o mesmo email nunca é promovida.
- **Segredo do JWT validado na inicialização**: se `AppSettings:Secret` estiver ausente ou tiver menos de 32 bytes, a API não sobe e mostra uma mensagem explicando como configurá-lo.

## Tecnologias

C# · ASP.NET Core 10 · Entity Framework Core 10 · SQL Server · JWT Bearer · ASP.NET Core Identity (`PasswordHasher`) · Swagger (Swashbuckle) · xUnit v3 · SQLite (testes) · GitHub Actions · Docker

## Como rodar

Pré-requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download) e um SQL Server acessível (LocalDB, Express, Docker…).

O segredo do JWT (`AppSettings:Secret`) e a connection string **não ficam no repositório**: o `appsettings.json` traz o segredo vazio. Configure-os antes de rodar.

**Opção 1 — `dotnet user-secrets`** (desenvolvimento; o projeto já tem `UserSecretsId`):

```bash
cd Gameficacao
dotnet user-secrets set "AppSettings:Secret" "$(openssl rand -base64 48)"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\MSSQLLocalDB;Database=Desbravadores;Trusted_Connection=True;TrustServerCertificate=True"

# opcional: primeiro líder
dotnet user-secrets set "BootstrapLider:Name" "Diretor"
dotnet user-secrets set "BootstrapLider:Email" "diretor@clube.com"
dotnet user-secrets set "BootstrapLider:Password" "<senha forte>"
```

**Opção 2 — variáveis de ambiente** (servidor, container, CI):

```bash
export AppSettings__Secret="<string aleatória com 32+ caracteres>"
export ConnectionStrings__DefaultConnection="Server=...;Database=Desbravadores;..."
```

(No PowerShell: `$env:AppSettings__Secret = "..."`.)

Depois, crie ou atualize o banco e suba a API:

```bash
cd Gameficacao
dotnet tool restore
dotnet ef database update
dotnet run
```

A documentação fica em `https://localhost:5001/swagger` (ambiente Development, ou com `Swagger:Enabled=true`). Faça login em `POST /api/Usuario/authenticate` e use o token no botão **Authorize**.

### Docker

```bash
docker build -t desbravadores-api .
docker run -p 8080:8080 -e AppSettings__Secret="..." -e ConnectionStrings__DefaultConnection="..." desbravadores-api
```

## Testes

```bash
dotnet test
```

São 64 testes (xUnit v3):

- **Unitários**: hash de senha e migração das senhas antigas, validação do segredo do JWT, geração e validação do token, regras de perfil e criação do primeiro líder.
- **Integração** (`WebApplicationFactory` com SQLite em memória, sem precisar de SQL Server): cadastro e login, nenhuma resposta com senha, Desbravador não consegue criar nem promover Líder, `PUT /api/Atividade` retorna 2xx, todos os endpoints protegidos retornam 401 sem token, `/health`, a API não sobe sem segredo, e as rotas `api/Usuario` e `api/Users`.

O CI (GitHub Actions) compila em Release, roda os testes, aplica todas as migrations num SQL Server 2022 descartável e gera a imagem Docker.

## Endpoints

| Método | Rota | Acesso |
| --- | --- | --- |
| POST | `/api/Usuario/register` | público (o `role` só vale para Líder autenticado) |
| POST | `/api/Usuario/authenticate` | público |
| GET | `/api/Usuario/Lideres`, `/Desbravadores`, `/Desbravadores/{unidadeId}`, `/ListDBVS` | Líder |
| PUT | `/api/Usuario` (nome, ano, pontuação, nível) | Líder |
| PUT | `/api/Usuario/{id}/role` | Líder (não em si mesmo) |
| GET/POST/PUT | `/api/Unidade`, GET `/api/Unidade/UnidadesList`, DELETE `/api/Unidade/{id}` | Líder |
| POST | `/api/Atividade` | Líder |
| PUT | `/api/Atividade` | participante (relatório) ou líder da unidade (finaliza) |
| GET | `/api/Atividade/atividadeslider` · `/api/Atividade/atividadesdesbravador` | Líder · Desbravador |
| GET | `/health` | público |

Todas as rotas `/api/Usuario/*` também respondem em `/api/Users/*`, que é o caminho usado pelo app. Os erros de negócio vêm como ProblemDetails com os campos extras `message` e `sucess: false` (com essa grafia), que o app lê.

## Estrutura

- `Gameficacao/Controllers`: `UsuarioController`, `UnidadeController`, `AtividadeController`.
- `Gameficacao/Contracts`: DTOs de entrada e saída.
- `Gameficacao/Security`: hash de senha, token JWT, regras de perfil, validação do segredo, primeiro líder.
- `Gameficacao/models` e `Gameficacao/Data`: entidades e `DataContext` (EF Core).
- `Gameficacao/Migrations`: migrations do EF Core.
- `tests/Desbravadores.Tests`: testes unitários e de integração.

## Licença

[MIT](LICENSE) © César Henrique Alves Oncala

---

## 🇺🇸 English

REST API for a Pathfinders (Desbravadores) club, built with ASP.NET Core 10, EF Core 10, SQL Server and JWT authentication. It is the back-end of my final-year project (TCC). The React Native mobile app lives in **[CesarOncala/TCCDBV](https://github.com/CesarOncala/TCCDBV)**.

**Features:** users with `Lider` (leader) and `Desbravador` (member) roles; units (groups of members, leader-only); activities assigned to a unit's members, where members submit a report and the unit's leader finishes the activity; ProblemDetails errors; a `/health` endpoint; Swagger UI (in Development).

**Score and level:** `Score` and `Nivel` are part of the model and the JWT, but the API does **not** calculate them. A leader sets them by hand in the app's member screen (`PUT /api/Usuario`). The API only validates them: score ≥ 0, and level 0–6, matching the six classes shown in the app.

### Security

- Passwords are hashed with ASP.NET Core Identity's `PasswordHasher<T>` (salted PBKDF2-HMAC-SHA512) and are never returned. All responses use DTOs.
- The `HashPasswords` migration renames the plaintext `password` column to `PasswordHash` and tags existing plaintext values with `legacy:`. Each one is checked in constant time and re-hashed on that user's next successful login.
- Registration **always creates a Desbravador**. The `role` field is honoured only when the caller is an authenticated Lider. Only a Lider can promote or demote users (`PUT /api/Usuario/{id}/role`), never themselves. Every endpoint requires a token except `register`, `authenticate` and `/health`.
- To create the first leader on an empty database, set `BootstrapLider:Name`, `BootstrapLider:Email` and `BootstrapLider:Password`. The API creates that leader at startup if none exists, and never promotes an existing account.
- The JWT secret is validated at startup: if it is missing or shorter than 32 bytes, the app refuses to start and says how to set it.

### Run

Requires the .NET 10 SDK and a SQL Server. Secrets are not in the repository. Set them with user-secrets (the project already has a `UserSecretsId`) or with environment variables:

```bash
cd Gameficacao
dotnet user-secrets set "AppSettings:Secret" "$(openssl rand -base64 48)"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=Desbravadores;..."
# or: AppSettings__Secret / ConnectionStrings__DefaultConnection environment variables
dotnet tool restore
dotnet ef database update
dotnet run
```

Then open `https://localhost:5001/swagger`. A `Dockerfile` is included: `docker build -t desbravadores-api .`

### Test

`dotnet test` runs 64 xUnit v3 tests. Unit tests cover password hashing, secret validation, tokens and role rules. Integration tests use `WebApplicationFactory` with SQLite in-memory, so no SQL Server is needed. They cover register/login, a Desbravador being unable to create or promote a Lider, `PUT /api/Atividade` returning 2xx, and 401 on every protected endpoint without a token. CI also applies all migrations to a throwaway SQL Server 2022 container and builds the Docker image.

**API compatibility:** `api/Usuario` is the canonical route, and `api/Users` is kept as an alias because the mobile app uses it.

License: [MIT](LICENSE).
