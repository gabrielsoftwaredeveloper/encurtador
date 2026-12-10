# Implementation Plan: Encurtador de Links

**Branch**: `001-encurtador-links` | **Date**: 2026-12-09 | **Spec**: [spec.md](./spec.md)

**Input**: Especificação de [Encurtador de Links](./spec.md) e decisões técnicas fornecidas para esta fase.

## Summary

Implementar uma API Minimal em .NET 10 para criar, redirecionar e consultar links curtos persistidos em SQLite por EF Core. A camada Application conterá o `LinkService` e as regras de negócio; um repositório abstrai a persistência. A unicidade será protegida por validação no serviço e índice único no banco, e acessos válidos serão contabilizados com uma atualização atômica no banco. O desenho mantém a persistência substituível por PostgreSQL sem levar detalhes de provider para a aplicação.

As contagens são públicas para quem conhece o código curto, conforme clarificação; portanto, esta versão não cria nem armazena uma chave de gerenciamento. Códigos gerados e personalizados usam o alfabeto acordado sem caracteres ambíguos.

## Technical Context

**Language/Version**: C# com .NET 10  
**Primary Dependencies**: ASP.NET Core Minimal APIs; EF Core 10 com provider SQLite; xUnit; EF Core Design como dependência privada de tooling no projeto API; pacote de teste de integração ASP.NET Core  
**Storage**: Arquivo SQLite persistente, com connection string configurável e acesso por EF Core  
**Testing**: Testes unitários xUnit para regras do `LinkService`; testes de integração HTTP usando SQLite relacional  
**Target Platform**: Serviço web ASP.NET Core executado em uma plataforma compatível com .NET 10  
**Project Type**: Web service API  
**Performance Goals**: Nenhuma meta formal de tempo de resposta foi definida. Os testes verificam correção de contagem, concorrência de unicidade e persistência.  
**Constraints**: URLs http/https de até 2048 caracteres; código gerado com 7 caracteres e código personalizado de 4 a 20, usando `23456789ABCDEFGHJKMNPQRSTUVWXYZ` sem diferenciar maiúsculas de minúsculas; sem cadastro, login, domínio por link, análise geográfica, edição de destino, limite específico de criação ou meta de latência. As contagens são públicas para quem conhece o código.  
**Scale/Scope**: Sem meta quantitativa de volume ou disponibilidade nesta versão; um recurso de links e seus fluxos de criação, redirecionamento e consulta de contagem.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Application Service Boundary — PASS**: `LinksEndpoints.cs` apenas interpreta HTTP, chama `LinkService` e converte resultados em respostas; o acesso a dados fica atrás da abstração de repositório.
- **HTTP and Domain Separation — PASS**: validação, criação, expiração, unicidade e contabilização pertencem à camada Application, não aos endpoints.
- **EF Core Persistence — PASS**: toda persistência usa EF Core; provider SQLite é configurado na Infrastructure. O incremento usa LINQ com `ExecuteUpdateAsync`, sem SQL manual ou detalhes de provider na aplicação.
- **Unit Testing of Business Rules — PASS**: regras do `LinkService` terão testes unitários xUnit para resultados válidos e inválidos.
- **Integration Testing of Happy Paths — PASS**: cada endpoint terá pelo menos um teste HTTP de integração verificando resposta e efeito observável.
- **Validation Error Contract — PASS**: erros de validação, incluindo URL, formato e código personalizado repetido, retornam HTTP 400 com `ProblemDetails` em português.
- **Dependency Justification — PASS**: EF Core SQLite é necessário para persistência; EF Core Design fica como dependência privada no projeto API de inicialização para que `dotnet ef` descubra a aplicação e gere migrations, sem fluir como dependência de runtime para consumidores; xUnit é exigido pela constituição e pelo pedido; o pacote de testes HTTP é justificado em [research.md](./research.md). Não será incluída biblioteca de hash, pois a contagem foi definida como pública e não há chave de gerenciamento.
- **Language and Naming — PASS**: nomes de classes e arquivos em inglês; mensagens de erro da API em português.
- **Additional Constraints — PASS**: .NET 10, C# Minimal APIs, EF Core e fronteira substituível de provider são preservados.
- **Governance — PASS**: o plano segue a constituição; nenhuma alteração de código ou commit faz parte desta fase.

### Post-Design Re-Check

- **PASS**: o desenho mantém todos os acessos a dados atrás do repositório, e os endpoints chamam apenas `LinkService`.
- **PASS**: o incremento condicional é expresso em EF Core, não em SQL manual; a Infrastructure traduz conflitos do índice único para resultados da aplicação.
- **PASS**: `Database:Provider` escolhe o provider na composição da aplicação (`Sqlite` nesta versão); uma futura opção PostgreSQL ficará na Infrastructure e terá migrations próprias.
- **PASS**: testes xUnit cobrem regras de negócio, enquanto testes HTTP de integração cobrem o caminho feliz e os efeitos persistidos de cada endpoint.
- **PASS**: validação HTTP usa 400 com `ProblemDetails` em português; respostas para código inexistente e expirado não redirecionam nem incrementam.
- **PASS**: nenhuma dependência sem justificativa foi introduzida; EF Core Design fica privado no projeto startup para migrations, e não há chave secreta para armazenar, pois a consulta da contagem é pública.

## Project Structure

### Documentation (this feature)

```text
specs/001-encurtador-links/
├── plan.md
├── research.md
├── data-model.md
├── contracts/
│   └── openapi.yaml
└── quickstart.md
```

### Source Code (repository root)

```text
LinkShortener.sln
src/
├── LinkShortener.Api/
│   ├── Program.cs
│   ├── Endpoints/
│   │   └── LinksEndpoints.cs
│   └── Contracts/
│       └── Links/
├── LinkShortener.Application/
│   └── Links/
│       ├── LinkService.cs
│       ├── LinkOperations.cs
│       ├── ILinkRepository.cs
│       ├── ILinkCodeGenerator.cs
│       ├── LinkCodeGenerator.cs
│       └── ShortLink.cs
└── LinkShortener.Infrastructure/
    └── Persistence/
        ├── LinksDbContext.cs
        ├── LinkRepository.cs
        ├── DependencyInjection.cs
        └── Migrations/
            └── Sqlite/
tests/
├── LinkShortener.UnitTests/
└── LinkShortener.IntegrationTests/
```

**Structure Decision**: O repositório ainda não contém solução nem projetos de aplicação; esta estrutura é a base proposta para implementação. Três projetos de runtime isolam HTTP, casos de uso e persistência sem criar uma camada Domain independente desnecessária: a entidade e as regras do recurso ficam na camada Application, conforme a responsabilidade solicitada para `LinkService`. Um único `LinksEndpoints.cs` reúne os endpoints do recurso Links. Testes unitários e de integração ficam separados para provar, respectivamente, regras sem HTTP e fluxos HTTP reais.

O provider SQLite fica concentrado em Infrastructure. `Database:Provider` seleciona `Sqlite` nesta versão, e `ConnectionStrings:Links` define o arquivo; ambos são configuração de inicialização. Uma futura inclusão de PostgreSQL exigirá adicionar seu provider e migrations próprias, sem mudanças em Application ou nos contratos. Migrations não são presumidas portáveis entre providers.
