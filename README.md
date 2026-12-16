# Desbravadores — API de gamificação

API REST em ASP.NET Core (.NET 5) com Entity Framework Core, SQL Server e autenticação JWT para gerenciar um clube de Desbravadores: membros, unidades e atividades, com pontuação e nível por usuário.

> 🇺🇸 English version below.

## Funcionalidades

- **Usuários** (`/api/Users`): cadastro (`register`) e login (`authenticate`) que devolve um JWT válido por 8 horas; listagem de líderes, de desbravadores (geral ou por unidade) e atualização de dados.
- **Perfis**: `Lider` e `Desbravador`, aplicados com `[Authorize(Roles = ...)]`. O token carrega id, perfil, ano de nascimento, `Nivel` e `Score` do usuário.
- **Unidades** (`/api/Unidade`, somente líder): criar, listar (com membros), editar e excluir. Impede nomes repetidos e impede que um membro esteja em duas unidades; membros retirados da unidade são desvinculados.
- **Atividades** (`/api/Atividade`): o líder cria atividades (título único) vinculadas a uma unidade; o líder vê as atividades das unidades que lidera e o desbravador vê as atividades das quais participa. Ao atualizar uma atividade, ela só é marcada como finalizada quando quem atualiza é um líder.
- Swagger UI com suporte a token Bearer.

## Tecnologias

C# · ASP.NET Core 5 · Entity Framework Core 5 · SQL Server · JWT Bearer · Swagger (Swashbuckle) · Newtonsoft.Json

## Como rodar

Pré-requisitos: .NET 5 SDK e um SQL Server acessível.

O segredo do JWT (`AppSettings:Secret`) e a connection string **não estão versionados** — o `appsettings.json` traz o segredo vazio. Configure-os antes de rodar, por user-secrets (desenvolvimento) ou variáveis de ambiente.

**Opção 1 — `dotnet user-secrets`** (o projeto ainda não tem `UserSecretsId`, por isso o `init`):

```bash
cd Gameficacao
dotnet user-secrets init
dotnet user-secrets set "AppSettings:Secret" "<string aleatória longa>"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=Desbravadores;Trusted_Connection=True;TrustServerCertificate=True"
```

**Opção 2 — variáveis de ambiente:**

```bash
export AppSettings__Secret="<string aleatória longa>"
export ConnectionStrings__DefaultConnection="Server=localhost;Database=Desbravadores;Trusted_Connection=True;TrustServerCertificate=True"
```

(No PowerShell: `$env:AppSettings__Secret = "..."`.)

O segredo assina os tokens com HMAC-SHA256: use uma string aleatória longa (pelo menos 32 caracteres), por exemplo gerada com `openssl rand -base64 48`. Nunca a coloque no `appsettings.json`.

Depois, crie o banco e suba a API:

```bash
cd Gameficacao
dotnet tool restore
dotnet ef database update
dotnet run
```

A documentação fica em `https://localhost:5001/swagger`. Cadastre um usuário em `POST /api/Users/register`, faça login em `POST /api/Users/authenticate` e use o token no botão **Authorize** do Swagger.

## Estrutura

- `Gameficacao/Controllers` — `UsuarioController.cs` (rota `api/Users`), `UnidadeController.cs`, `AtividadeController.cs`.
- `Gameficacao/models` — `Usuario`, `Unidade`, `Atividade`, `UsuarioDTO`.
- `Gameficacao/Data/DataContext.cs` — relacionamentos: usuário pertence a uma unidade, unidade tem atividades, usuário e atividade em N:N.
- `Gameficacao/Migrations` — migrations do EF Core.

---

## 🇺🇸 English

REST API for a Pathfinders (Desbravadores) club, built with ASP.NET Core 5, EF Core 5, SQL Server and JWT authentication. It manages users with `Lider` (leader) and `Desbravador` (member) roles, units (groups of members, leader-only) and activities assigned to units; users have a score and level that are carried in the JWT. Swagger UI is included.

**How to run:** the JWT secret and the connection string are not in the repo. Set them with `dotnet user-secrets init` + `dotnet user-secrets set "AppSettings:Secret" ...` / `"ConnectionStrings:DefaultConnection" ...`, or with the environment variables `AppSettings__Secret` and `ConnectionStrings__DefaultConnection`. The secret must be a long random string (32+ characters). Then, in `Gameficacao/`, run `dotnet tool restore`, `dotnet ef database update` and `dotnet run`, and open `https://localhost:5001/swagger`.
