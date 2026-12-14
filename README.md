# 🎬 Filmoteca

[![CI](https://github.com/johnatan-flores/filmoteca/actions/workflows/ci.yml/badge.svg)](https://github.com/johnatan-flores/filmoteca/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Angular](https://img.shields.io/badge/Angular-standalone%20%2B%20signals-DD0031?logo=angular)
![SQLite](https://img.shields.io/badge/SQLite-EF%20Core-003B57?logo=sqlite)

Aplicação full stack para organizar filmes assistidos e a lista de "quero assistir", com notas, reviews e um dashboard de estatísticas. Os dados dos filmes (pôster, sinopse, gêneros) vêm da API do **TMDB**.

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

## 🧱 Stack

| Camada | Tecnologias |
|---|---|
| **Back-end** | ASP.NET Core 10 (Web API), Entity Framework Core 10, SQLite, OpenAPI + Scalar |
| **Front-end** | Angular (standalone components, signals, lazy loading), RxJS, CSS puro |
| **Testes** | xUnit, `WebApplicationFactory` (testes de integração), Playwright (capturas) |
| **DevOps** | GitHub Actions (CI), Dev Container / GitHub Codespaces |

## 🏗️ Arquitetura

```mermaid
flowchart LR
    U[Navegador] --> A[Angular SPA]
    A -- "/api/* (proxy em dev)" --> B[ASP.NET Core API]
    B -- EF Core --> D[(SQLite)]
    B -- "HttpClient tipado" --> T[API do TMDB]
```

## 🧠 Decisões técnicas

- **DTOs de entrada e saída**: a API nunca expõe a entidade do banco, o que permite evoluir o modelo sem quebrar os clientes.
- **Validação em duas camadas**: DataAnnotations e `IValidatableObject` na API (erros no padrão **ProblemDetails**, RFC 9457) e `CHECK constraint` no banco como última linha de defesa.
- **Integração com o TMDB isolada** num *typed HttpClient*, com *options pattern* e **fail fast**: sem token configurado, a API nem sobe. Falhas do TMDB viram **502**, e não 500.
- **Segredos fora do código**: o token vem de variável de ambiente (`TMDB__TOKEN`) e nunca vai para o repositório.
- **Filtros dinâmicos com `IQueryable`**: cada filtro só entra na consulta se informado, gerando um único SQL. A paginação tem desempate por `Id` para ordem estável.
- **Estatísticas agregadas em memória**: simples e suficiente para o volume de uma coleção pessoal. Com grande volume, a agregação iria para o banco (`GROUP BY`).
- **Front reativo com signals**: estado em `signal()`/`computed()`, busca com *debounce* e cancelamento (`switchMap`), e regra de negócio espelhada na tela para evitar erros previsíveis.
- **Testes de integração reais**: cada teste sobe a API com banco SQLite próprio (aplicando as migrations) e um **TMDB simulado**, o que permite testar inclusive o TMDB fora do ar.

## 🔌 Endpoints principais

| Método | Rota | Descrição |
|---|---|---|
| `GET` | `/api/filmes` | Lista com filtros (`termo`, `status`, `genero`, `anoDe`, `anoAte`, `notaMinima`, `ordenarPor`, `direcao`) e paginação |
| `GET` | `/api/filmes/{id}` | Detalhes de um filme |
| `POST` | `/api/filmes` | Cadastro manual |
| `PUT` | `/api/filmes/{id}` | Atualização |
| `PATCH` | `/api/filmes/{id}/assistir` | Marca como assistido (nota, review e data) |
| `DELETE` | `/api/filmes/{id}` | Remoção |
| `GET` | `/api/filmes/generos` | Gêneros presentes na coleção |
| `GET` | `/api/tmdb/buscar?termo=` | Busca no TMDB, indicando os filmes já cadastrados |
| `POST` | `/api/tmdb/importar/{tmdbId}` | Importa um filme do TMDB |
| `GET` | `/api/estatisticas` | Dados do dashboard |

Documentação interativa em `/scalar` (ambiente de desenvolvimento).

## 🚀 Como rodar

Pré-requisito: um token de leitura da API do TMDB (gratuito, em [themoviedb.org](https://www.themoviedb.org/settings/api) → *API Read Access Token*).

### Opção 1: GitHub Codespaces (sem instalar nada)

1. Em **Settings → Codespaces → Secrets** da sua conta, crie o segredo `TMDB__TOKEN` com o token e libere-o para este repositório.
2. Clique no botão **Abrir no GitHub Codespaces**, no topo deste README. O ambiente já vem com .NET 10 e Node.
3. Em dois terminais:

```bash
# Terminal 1 — API (http://localhost:5000)
cd backend/Filmoteca.Api
dotnet ef database update
dotnet run --urls http://localhost:5000
```

```bash
# Terminal 2 — Front (http://localhost:4200)
cd frontend
npm install
npm start
```

### Opção 2: Localmente

Requer o [.NET 10 SDK](https://dotnet.microsoft.com/download) e o [Node.js LTS](https://nodejs.org/). O token fica nos *user secrets* (fora do repositório):

```bash
cd backend/Filmoteca.Api
dotnet user-secrets init
dotnet user-secrets set "Tmdb:Token" "SEU_TOKEN_AQUI"
dotnet tool install --global dotnet-ef
dotnet ef database update
dotnet run --urls http://localhost:5000
```

O front sobe igual ao da opção 1.

## 🧪 Testes

```bash
dotnet test
```

São 17 testes de integração cobrindo CRUD, validações, filtros, paginação, a integração com o TMDB (simulado) e as estatísticas. Eles rodam automaticamente no **GitHub Actions** a cada push, junto com o build de produção do Angular.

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
├── .github/workflows/      # pipeline de CI
├── backend/Filmoteca.Api/
│   ├── Controllers/        # Filmes, Tmdb, Estatisticas
│   ├── Data/               # DbContext
│   ├── Dtos/               # contratos de entrada/saída
│   ├── Migrations/         # histórico do banco
│   ├── Models/             # entidades
│   └── Tmdb/               # cliente HTTP do TMDB
├── docs/prints/            # prints e GIFs do README
├── ferramentas/capturas/   # script Playwright que gera as imagens
├── frontend/src/app/
│   ├── componentes/        # cartão de filme, estrelas
│   ├── core/               # serviço da API, modelos, erros
│   └── paginas/            # filmoteca, adicionar, detalhes, estatísticas
└── tests/Filmoteca.Api.Tests/
```

## 🗺️ Próximos passos

- [ ] Autenticação e coleções por usuário
- [ ] Deploy (Azure App Service + Azure Static Web Apps)
- [ ] Testes do front-end
- [ ] Importação em lote (ex.: histórico do Letterboxd)

## 🙏 Créditos

Dados e imagens de filmes fornecidos pelo [TMDB](https://www.themoviedb.org). Este produto usa a API do TMDB, mas não é endossado nem certificado pelo TMDB.

## 👤 Autor

**Johnatan Flores**: desenvolvedor, com foco em dados e automação.
[GitHub](https://github.com/johnatan-flores) · [Portfólio](https://johnatan-flores.github.io)
