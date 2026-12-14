# 🎬 Filmoteca

[![CI](https://github.com/johnatan-flores/filmoteca/actions/workflows/ci.yml/badge.svg)](https://github.com/johnatan-flores/filmoteca/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Angular](https://img.shields.io/badge/Angular-standalone%20%2B%20signals-DD0031?logo=angular)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-Neon-4169E1?logo=postgresql)
![Docker](https://img.shields.io/badge/Docker-Render-2496ED?logo=docker)

Aplicação full stack para organizar filmes assistidos e a lista de "quero assistir", com notas, reviews e um dashboard de estatísticas. Os dados dos filmes (pôster, sinopse, gêneros) vêm da API do **TMDB**.

### 🌐 [Ver ao vivo → filmoteca-4mtx.onrender.com](https://filmoteca-4mtx.onrender.com)

> Hospedado no plano gratuito do Render: se ninguém acessou nos últimos 15 minutos, o primeiro carregamento pode levar até 1 minuto enquanto o servidor "acorda". Visitantes navegam livremente; adicionar, avaliar e remover filmes exige login de administrador.

[![Abrir no GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/johnatan-flores/filmoteca)

## 📸 Demonstração

**Navegação, filtros, detalhes e estatísticas**

![Navegando pela Filmoteca](docs/prints/demo-navegacao.gif)

**Busca no TMDB e importação com um clique**

![Adicionando um filme pelo TMDB](docs/prints/demo-adicionar.gif)

| Minha filmoteca | Adicionar filme (TMDB) |
|---|---|
| ![Minha filmoteca](docs/prints/filmoteca.png) | ![Adicionar filme](docs/prints/adicionar.png) |
| **Detalhes e avaliação** | **Estatísticas** |
| ![Detalhes](docs/prints/detalhes.png) | ![Estatísticas](docs/prints/estatisticas.png) |

> As imagens são geradas automaticamente por `ferramentas/capturas` (Playwright + ffmpeg) com `npm run capturar`.

## ✨ Funcionalidades

- **Busca no TMDB** e importação com um clique (título em português, pôster, sinopse e gêneros)
- **Watchlist e assistidos**, com mudança de status
- **Avaliação** de 1 a 5 estrelas, data em que assistiu e review
- **Filtros combináveis**: título, status, gênero e ordenação, com paginação
- **Dashboard**: totais, nota média, distribuição de notas, gêneros mais assistidos e filmes por mês
- **Modo vitrine**: qualquer pessoa navega; só o administrador (com senha) edita

## 🧱 Stack

| Camada | Tecnologias |
|---|---|
| **Back-end** | ASP.NET Core 10 (Web API), Entity Framework Core 10, PostgreSQL (Npgsql), OpenAPI + Scalar |
| **Front-end** | Angular (standalone components, signals, lazy loading), RxJS, CSS puro |
| **Testes** | xUnit, `WebApplicationFactory` (testes de integração), Playwright (capturas) |
| **Infra** | Docker (multi-stage), Render, Neon (Postgres serverless), GitHub Actions (CI), Dev Container / Codespaces |

## 🏗️ Arquitetura

```mermaid
flowchart LR
    U[Navegador] --> C["Container Docker no Render<br/>ASP.NET Core API + Angular"]
    C -- "EF Core (Npgsql)" --> D[("PostgreSQL · Neon")]
    C -- "HttpClient tipado" --> T[API do TMDB]
```

Um único container serve o Angular compilado e a API no mesmo endereço: sem CORS e com o cookie de login protegido por `SameSite=Strict`.

## 🧠 Decisões técnicas

- **DTOs de entrada e saída**: a API nunca expõe a entidade do banco, o que permite evoluir o modelo sem quebrar os clientes.
- **Validação em duas camadas**: DataAnnotations e `IValidatableObject` na API (erros no padrão **ProblemDetails**, RFC 9457) e `CHECK constraint` no banco como última linha de defesa.
- **Login de administrador com cookie** `HttpOnly` + `SameSite=Strict` + `Secure` (proteção contra XSS e CSRF), comparação de senha em tempo constante e **limite de 5 tentativas por minuto** por IP.
- **Segredos fora do código e fail fast**: token do TMDB, senha de admin e connection string vêm de variáveis de ambiente; sem eles, a API nem sobe.
- **Integração com o TMDB isolada** num *typed HttpClient*, com *options pattern*. Falhas do TMDB viram **502**, e não 500.
- **Filtros dinâmicos com `IQueryable`**: cada filtro só entra na consulta se informado, gerando um único SQL. Ordenações deixam valores vazios sempre no fim (o Postgres colocaria `NULL` no topo em ordem decrescente).
- **Pronto para nuvem**: lê a porta do provedor, confia nos cabeçalhos do proxy, aplica migrations ao subir e expõe `/health` **sem consultar o banco** (não acorda o Postgres serverless nem gasta a cota gratuita).
- **Chaves do Data Protection no banco**: o container pode reiniciar ou dormir sem desconectar o administrador.
- **Estatísticas agregadas em memória**: simples e suficiente para uma coleção pessoal. Com grande volume, a agregação iria para o banco (`GROUP BY`).
- **Front reativo com signals**: estado em `signal()`/`computed()`, busca com *debounce* e cancelamento (`switchMap`), guard de rota e interceptor para sessão expirada.
- **Testes de integração** sobem a API inteira com banco SQLite temporário e um **TMDB simulado** (inclusive fora do ar). *Trade-off consciente*: rápidos e sem servidor de banco no CI; num projeto maior, eu usaria Testcontainers com Postgres real.

## 🔌 Endpoints principais

🔒 = exige login de administrador

| Método | Rota | Descrição |
|---|---|---|
| `GET` | `/api/filmes` | Lista com filtros (`termo`, `status`, `genero`, `anoDe`, `anoAte`, `notaMinima`, `ordenarPor`, `direcao`) e paginação |
| `GET` | `/api/filmes/{id}` | Detalhes de um filme |
| `GET` | `/api/filmes/generos` | Gêneros presentes na coleção |
| `GET` | `/api/estatisticas` | Dados do dashboard |
| `POST` 🔒 | `/api/filmes` | Cadastro manual |
| `PUT` 🔒 | `/api/filmes/{id}` | Atualização |
| `PATCH` 🔒 | `/api/filmes/{id}/assistir` | Marca como assistido (nota, review e data) |
| `DELETE` 🔒 | `/api/filmes/{id}` | Remoção |
| `GET` 🔒 | `/api/tmdb/buscar?termo=` | Busca no TMDB, indicando os filmes já cadastrados |
| `POST` 🔒 | `/api/tmdb/importar/{tmdbId}` | Importa um filme do TMDB |
| `POST` | `/api/auth/entrar` · `/api/auth/sair` | Login e logout do administrador |
| `GET` | `/api/auth/sessao` | Informa se há sessão de administrador |
| `GET` | `/health` | Health check |

Documentação interativa em `/scalar` (somente em desenvolvimento).

## 🚀 Como rodar

Você vai precisar de:
- um token de leitura da API do TMDB (gratuito, em [themoviedb.org](https://www.themoviedb.org/settings/api) → *API Read Access Token*);
- um banco Postgres (o [Neon](https://neon.com) tem plano gratuito) e a connection string no formato .NET (`Host=...;Database=...;Username=...;Password=...`);
- uma senha de administrador com 12 ou mais caracteres.

### Opção 1: GitHub Codespaces (sem instalar nada)

1. Em **Settings → Codespaces → Secrets** da sua conta, crie os segredos `TMDB__TOKEN`, `ADMIN__SENHA` e `CONNECTIONSTRINGS__FILMOTECA` e libere-os para este repositório.
2. Clique em **Abrir no GitHub Codespaces**, no topo deste README. O ambiente já vem com .NET 10 e Node.
3. Em dois terminais:

```bash
# Terminal 1 — API (http://localhost:5000); as migrations são aplicadas ao subir
cd backend/Filmoteca.Api
dotnet run --urls http://localhost:5000
```

```bash
# Terminal 2 — Front (http://localhost:4200)
cd frontend
npm install
npm start
```

### Opção 2: Localmente

Requer o [.NET 10 SDK](https://dotnet.microsoft.com/download) e o [Node.js LTS](https://nodejs.org/). Os segredos ficam nos *user secrets* (fora do repositório):

```bash
cd backend/Filmoteca.Api
dotnet user-secrets set "Tmdb:Token" "SEU_TOKEN"
dotnet user-secrets set "Admin:Senha" "SUA_SENHA_DE_ADMIN"
dotnet user-secrets set "ConnectionStrings:Filmoteca" "Host=...;Database=...;Username=...;Password=..."
dotnet run --urls http://localhost:5000
```

O front sobe igual ao da opção 1.

### Opção 3: Docker

```bash
docker build -t filmoteca .
docker run -p 8080:8080 \
  -e TMDB__TOKEN="..." -e Admin__Senha="..." \
  -e ConnectionStrings__Filmoteca="Host=...;..." \
  filmoteca
```

Acesse http://localhost:8080.

## 🧪 Testes

```bash
dotnet test
```

São 23 testes de integração cobrindo CRUD, validações, filtros, paginação, autenticação (incluindo limite de tentativas), a integração com o TMDB (simulado) e as estatísticas. O **GitHub Actions** roda os testes, o build de produção do Angular e o build da imagem Docker a cada push; o Render só publica depois que o CI fica verde.

### Regerar prints e GIFs

Com a API e o front rodando:

```bash
cd ferramentas/capturas
npm install
npx playwright install --with-deps chromium
npm run capturar
```

## 📁 Estrutura

```
filmoteca/
├── .devcontainer/          # ambiente de desenvolvimento (Codespaces)
├── .github/workflows/      # pipeline de CI (API, front e imagem Docker)
├── Dockerfile              # imagem de produção multi-stage (Angular + .NET)
├── backend/Filmoteca.Api/
│   ├── Auth/               # opções do administrador
│   ├── Controllers/        # Filmes, Tmdb, Estatisticas, Auth
│   ├── Data/               # DbContext
│   ├── Dtos/               # contratos de entrada/saída
│   ├── Migrations/         # histórico do banco (Postgres)
│   ├── Models/             # entidades
│   └── Tmdb/               # cliente HTTP do TMDB
├── docs/prints/            # prints e GIFs do README
├── ferramentas/
│   ├── capturas/           # script Playwright que gera as imagens
│   └── migracao/           # importação de dados entre ambientes
├── frontend/src/app/
│   ├── componentes/        # cartão de filme, estrelas
│   ├── core/               # serviço da API, autenticação, modelos, erros
│   └── paginas/            # filmoteca, adicionar, detalhes, estatísticas, entrar
└── tests/Filmoteca.Api.Tests/
```

## 🗺️ Próximos passos

- [x] Deploy (Docker no Render + Postgres no Neon)
- [x] Login de administrador
- [ ] Testes de integração com Postgres real (Testcontainers)
- [ ] Testes do front-end
- [ ] Importação em lote (ex.: histórico do Letterboxd)
- [ ] Domínio próprio

## 🙏 Créditos

Dados e imagens de filmes fornecidos pelo [TMDB](https://www.themoviedb.org). Este produto usa a API do TMDB, mas não é endossado nem certificado pelo TMDB.

## 👤 Autor

**Johnatan Flores**: desenvolvedor, com foco em dados e automação.
[GitHub](https://github.com/johnatan-flores) · [Portfólio](https://johnatan-flores.github.io)
