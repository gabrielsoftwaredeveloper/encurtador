# Research: Encurtador de Links

## Decisions

### Camadas e Minimal APIs

- **Decision**: Usar .NET 10/C# com ASP.NET Core Minimal APIs e três projetos de runtime: API, Application e Infrastructure. Mapear criação, redirecionamento e consulta de acessos em um único arquivo de endpoints do recurso Links.
- **Rationale**: Atende às escolhas do usuário e à constituição: HTTP não acessa banco, regras ficam fora dos handlers e persistência mantém uma fronteira substituível.
- **Alternatives considered**: Endpoints com acesso direto ao `DbContext` foram rejeitados por violarem a fronteira de serviço. Um projeto Domain separado foi omitido para evitar uma camada adicional sem necessidade demonstrada; a entidade e o serviço de aplicação vivem em Application.
- **Reference**: [Minimal APIs quick reference (.NET 10)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0).

### EF Core, SQLite e substituição futura por PostgreSQL

- **Decision**: Usar o provider EF Core SQLite nesta versão, com connection string e seleção do provider concentradas na composição de Infrastructure. Application e os contratos de persistência não dependem de tipos SQLite.
- **Rationale**: Cumpre o requisito atual de persistência e deixa a decisão de provider fora das regras de negócio. PostgreSQL será uma implementação futura da mesma fronteira; seu pacote e conjunto de migrations serão adicionados quando esse provider entrar no escopo.
- **Alternatives considered**: EF Core InMemory foi rejeitado para integração porque não prova índice único relacional nem a atualização atômica usada para contagem. SQL manual/provider-specific foi rejeitado pela constituição e prejudicaria a substituição.
- **Caveat**: A troca de provider não torna os arquivos de migration intercambiáveis. SQLite tem limitações próprias de tipos e operações de schema; a futura implantação PostgreSQL precisa de migrations compatíveis com PostgreSQL.
- **Reference**: [EF Core SQLite provider limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations).

### Unicidade do código e concorrência

- **Decision**: `LinkService` valida previamente a disponibilidade do código para retornar erro claro; o banco aplica um índice único sobre o código normalizado como garantia final.
- **Rationale**: A checagem no serviço melhora a resposta comum, mas isoladamente permite que duas criações concorrentes observem o mesmo código como disponível. O índice único serializa a decisão no ponto de persistência e impede duplicidade. Infrastructure converte a violação de unicidade em resultado de domínio: código personalizado retorna erro de validação; colisão de código gerado provoca nova geração.
- **Alternatives considered**: Apenas checar antes de inserir foi rejeitado por não proteger contra corrida. Tratar colisões somente após falha do banco foi rejeitado por não oferecer feedback antecipado claro para código personalizado.

### Incremento atômico do contador

- **Decision**: O repositório executa uma única atualização EF Core que define `AccessCount` como o valor atual mais um, filtrada pelo código e pela validade temporal. `LinkService` não lê e regrava a contagem.
- **Rationale**: A expressão é traduzida em uma atualização no banco e evita a condição de corrida de read-modify-write na aplicação. O número de linhas afetadas informa se o link ainda estava ativo no instante da atualização; zero significa que não houve incremento e não deve haver redirecionamento.
- **Concurrency behavior**: O serviço obtém o destino imutável, verifica o estado e solicita a atualização condicional. A condição de expiração é repetida na atualização para cobrir a corrida em que o link expira após a leitura. Um resultado de uma linha autoriza o redirecionamento; zero linhas não conta acesso.
- **SQLite consideration**: SQLite serializa as escritas e permite apenas um escritor por vez; operações curtas de escrita são necessárias. A escrita continua sendo um único incremento no banco, e não uma regravação de valor lido pela aplicação.
- **Alternative rejected**: Ler o contador, somar em memória e chamar `SaveChanges` pode perder incrementos concorrentes.
- **References**: [EF Core ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete). `ExecuteUpdate` permite expressar o novo valor em função do valor atual, executa imediatamente e retorna o número de linhas afetadas; também não sincroniza entidades já rastreadas, então o caminho de incremento não deve misturar a atualização em massa com uma entidade rastreada que será salva. [SQLite isolation](https://www.sqlite.org/isolation.html) documents serialized writes and one writer at a time.

### Representação temporal

- **Decision**: A API aceita um instante ISO 8601 com offset, converte para UTC e a camada de persistência usa `DateTime` UTC para expiração.
- **Rationale**: SQLite não traduz comparações e ordenação de `DateTimeOffset` para SQL; a documentação recomenda `DateTime` e normalização UTC. A comparação no banco é necessária para impedir incrementos após expiração, inclusive na condição de atualização atômica.
- **Alternative rejected**: Manter `DateTimeOffset` diretamente na consulta de expiração no SQLite pode exigir avaliação no cliente, o que impediria a condição temporal atômica no banco.
- **Reference**: [EF Core SQLite provider limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations).

### Alfabeto e normalização de códigos

- **Decision**: Usar `23456789ABCDEFGHJKMNPQRSTUVWXYZ` para códigos gerados e personalizados. Tratar códigos sem distinção entre maiúsculas e minúsculas; persistir uma forma normalizada para índice e busca e conservar a forma de exibição escolhida para códigos personalizados.
- **Rationale**: Exclui `0`, `1`, `I`, `L` e `O`, reduzindo erros de leitura/transcrição; um único alfabeto torna previsíveis a validação e a geração.
- **Generation**: Gerar exatamente 7 caracteres com gerador criptograficamente seguro da biblioteca padrão, selecionando cada posição sem viés de módulo. Não é uma credencial: contagens são públicas e códigos personalizados podem ser previsíveis.
- **Alternatives considered**: Alfabeto Base 62 foi rejeitado por conter caracteres visualmente ambíguos. Permitir letras e dígitos mais amplos em códigos personalizados foi rejeitado pela decisão explícita de aplicar o alfabeto restrito a todos os códigos.

### Comportamento HTTP de redirecionamento

- **Decision**: A rota de código retorna HTTP 302 para o destino e `Cache-Control: no-store`; links inexistentes retornam 404 e expirados retornam 410, sem redirecionar nem incrementar.
- **Rationale**: Redirecionamento permanente/cacheável pode fazer navegadores reutilizarem o destino sem voltar ao serviço, impedindo que cada acesso seja contado. A resposta temporária e não armazenável mantém o pedido de redirecionamento passando pelo contador.
- **Count visibility**: `GET /api/links/{code}/stats` é público para quem conhece o código, conforme resposta do usuário. A menção inicial a uma chave de gerenciamento foi considerada não aplicável após a confirmação de que a contagem deve ser pública; nenhum segredo ou hash de gerenciamento será criado.

### Dependências e testes

- **Decision**: Usar EF Core SQLite e tooling de design para migrations, xUnit para regras e `Microsoft.AspNetCore.Mvc.Testing` para exercitar a Minimal API em integração com SQLite relacional.
- **Rationale**: EF Core SQLite é o provider requerido; tooling permite criar/aplicar migrations. xUnit é exigido pela constituição e pelo usuário. O host de teste exercita o pipeline HTTP real, enquanto SQLite relacional permite verificar constraints, atualizações e persistência que um provider InMemory não representa.
- **Project impact**: `Microsoft.EntityFrameworkCore.Sqlite` pertence somente a Infrastructure. `Microsoft.EntityFrameworkCore.Design` pertence ao projeto API, usado como startup por `dotnet ef`, e é marcado `PrivateAssets=all` para não se tornar dependência transitiva de runtime. `Microsoft.AspNetCore.Mvc.Testing` pertence somente ao projeto de testes de integração; xUnit e o test SDK pertencem aos dois projetos de teste.
- **Alternatives considered**: Testes de endpoints somente com mocks não provam o pipeline nem a integração HTTP; SQLite em memória sem conexão mantida aberta não preservaria o mesmo banco entre operações; provider InMemory não oferece garantias relacionais.
- **Dependency policy**: Não adicionar biblioteca de hashing, cliente PostgreSQL ou framework de API adicional nesta versão. O futuro provider PostgreSQL exigirá justificativa e dependência separadas no plano que o introduzir.
- **References**: [Minimal APIs quick reference (.NET 10)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0), [ASP.NET Core integration tests (.NET 10)](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0), and [Testing with `dotnet test`](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test). The integration-testing guide documents `Microsoft.AspNetCore.Mvc.Testing` and `WebApplicationFactory` for hosting the real pipeline in tests.

## Resolved Inputs

- Sem meta formal de latência ou volume.
- Sem limite dedicado de frequência ou desafio humano para criação anônima.
- Contagem pública pelo código curto; não existe chave de gerenciamento.
- Destino imutável, expiração inclusiva no instante de expiração e acesso válido contado uma vez, de acordo com a especificação.
