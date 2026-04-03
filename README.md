# AssistenteInstagram

Solution organizada em arquitetura em camadas para um assistente focado na automação de interações com contas do Instagram.

## Estrutura dos projetos

| Projeto | Tipo | Responsabilidades |
| --- | --- | --- |
| `AssistenteInstagram.Web` | ASP.NET Core MVC | Aplicação web, apenas orquestra fluxos e delega chamadas para a camada de aplicação. |
| `AssistenteInstagram.Application` | Class Library | Casos de uso, contratos e serviços como `ActionRequestService`, além de DTOs e resultados padrões. |
| `AssistenteInstagram.Domain` | Class Library | Entidades, enums, value objects e classes base (`BaseEntity`, `AuditableEntity`). |
| `AssistenteInstagram.Persistence` | Class Library | Implementação do `AppDbContext`, repositórios EF Core e extensões de DI para SQL Server. |
| `AssistenteInstagram.Infrastructure` | Class Library | Integrações externas (Instagram, notificações) e processadores de background compartilhados. |
| `AssistenteInstagram.Worker` | Worker Service | Responsável por jobs e processamento em background reutilizando Application + Infrastructure. |

## Dependências entre camadas

- `Web` referencia `Application` e `Infrastructure` apenas para consumo via DI.
- `Application` referencia somente `Domain`.
- `Infrastructure` referencia `Application`, `Domain` e `Persistence` para implementar integrações concretas.
- `Persistence` referencia `Domain` para mapear entidades.
- `Worker` referencia `Application` e `Infrastructure` para executar jobs headless.
- `Domain` não depende de nenhuma outra camada.

## Persistência e EF Core

- `AppDbContext` expõe `DbSet` para todas as entidades iniciais e aplica configurações básicas (tabelas, relacionamentos, tamanho de campos).
- Pacotes instalados: `Microsoft.EntityFrameworkCore`, `SqlServer` e `Design`, todos na versão 8.0.3.
- Extensão `AddPersistence` registra o contexto, repositórios e `EntityFrameworkUnitOfWork`, já com connection string padrão para SQL Server local.

## Entidades e enums já modelados

- `User`, `InstagramAccount`, `ActionRequest`, `ApprovalDecision`, `ActionExecution`, `PostDraft`, `Notification`, `AuditLog`.
- Enums: `ActionRequestStatus`, `ApprovalDecisionStatus`, `ActionExecutionStatus`, `PostDraftStatus`, `NotificationStatus`.
- Value object `InstagramAccessToken` encapsula token + expiração.

## Background processing

- `ActionRequestProcessor` vive na Infrastructure e encapsula a lógica de leitura/processamento de solicitações pendentes via Application.
- O projeto Worker injeta `ActionRequestProcessor` + `JobScheduler` e executa um loop que processa pendências e emite heartbeats.

## Próximos passos sugeridos

1. Implementar controllers específicos (ex.: `ActionRequestsController`) chamando a camada de aplicação.
2. Adicionar migrations iniciais (`dotnet ef migrations add InitialCreate`).
3. Especificar integrações reais com a API do Instagram dentro de `InstagramIntegrationService`.
4. Implementar jobs concretos extendendo `BackgroundJobBase`.
