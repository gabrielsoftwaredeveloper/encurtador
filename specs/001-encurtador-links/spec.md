# Feature Specification: Encurtador de Links

**Feature Branch**: `001-encurtador-links`

**Created**: 2026-12-09

**Status**: Draft

**Input**: User description: "Um encurtador de links. O criador informa uma URL longa e recebe um link curto para compartilhar. Quem clica no link curto é redirecionado ao destino, e cada acesso é contado. O criador consegue consultar quantos acessos o link dele recebeu. Comportamentos esperados: o código do link é gerado automaticamente com 7 caracteres alfanuméricos; o criador pode escolher o próprio código, entre 4 e 20 caracteres; o código é único em todo o sistema; a URL de destino precisa ser http ou https e ter no máximo 2048 caracteres; o criador pode definir uma data de expiração para o link; link expirado não redireciona e não conta acesso; o contador nunca diminui; os links continuam válidos depois que a aplicação reinicia. Fora do escopo: cadastro e login de usuários, domínio personalizado, relatório geográfico, edição do destino de um link já criado."

## Clarifications

### Session 2026-12-09

- Q: Qual tempo de resposta os usuários devem esperar ao criar um link, redirecionar ou consultar a contagem? → A: Sem meta formal de tempo de resposta.
- Q: Que proteção contra criação anônima abusiva você quer exigir para novos links? → A: Não adicionar proteção contra abuso nesta versão.
- Q: Quem deve conseguir consultar a contagem de acessos de um link curto? → A: Qualquer pessoa que conheça o código curto pode consultar a contagem.
- Q: A regra de excluir caracteres ambíguos também deve limitar os códigos personalizados? → A: Aplicar a todos os códigos.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Criar link curto (Priority: P1)

Uma pessoa informa a URL de destino, opcionalmente escolhe um código e uma data de expiração, e recebe o link curto para compartilhar.

**Why this priority**: Criar um link é a capacidade principal e necessária para que qualquer pessoa use o serviço.

**Independent Test**: Criar um link com uma URL válida e verificar que o link curto retornado abre o destino informado.

**Acceptance Scenarios**:

1. **Given** uma URL http ou https válida de até 2048 caracteres e nenhum código personalizado, **When** a pessoa cria o link, **Then** recebe um link com um código de exatamente 7 caracteres do alfabeto alfanumérico sem caracteres ambíguos.
2. **Given** uma URL válida e um código personalizado de 4 a 20 caracteres do alfabeto permitido que ainda não está em uso, **When** a pessoa cria o link, **Then** recebe um link que usa exatamente esse código.
3. **Given** uma URL inválida, maior que 2048 caracteres, ou um código inválido ou já utilizado, **When** a pessoa tenta criar o link, **Then** recebe uma mensagem clara de validação e nenhum link é criado.
4. **Given** uma URL válida e uma data de expiração futura, **When** a pessoa cria o link, **Then** o link fica associado à data informada.
5. **Given** uma pessoa criando links válidos sem cadastro, **When** ela envia criações repetidas, **Then** a criação não é bloqueada por limite de frequência ou desafio de verificação humana nesta versão.

---

### User Story 2 - Acessar o destino por link curto (Priority: P1)

Uma pessoa que recebe um link curto pode abri-lo e chegar ao destino enquanto o link estiver válido.

**Why this priority**: O redirecionamento é o valor imediato que o link compartilhado precisa oferecer.

**Independent Test**: Abrir um link curto ativo e verificar o destino final e o incremento correspondente no contador.

**Acceptance Scenarios**:

1. **Given** um link curto existente e não expirado, **When** alguém o acessa, **Then** é redirecionado à URL de destino e o total de acessos aumenta em um.
2. **Given** um link curto cuja expiração foi atingida, **When** alguém o acessa, **Then** não é redirecionado ao destino e o total de acessos permanece inalterado.
3. **Given** um código que não corresponde a nenhum link, **When** alguém o acessa, **Then** recebe uma indicação de que o link não está disponível.
4. **Given** um link curto ativo, **When** a aplicação é reiniciada e o link é acessado novamente, **Then** ele continua redirecionando ao mesmo destino e conserva o total de acessos anterior antes de contabilizar o novo acesso.

---

### User Story 3 - Consultar acessos (Priority: P2)

A pessoa que criou um link, ou qualquer pessoa que conheça seu código curto, consulta quantas vezes ele foi acessado.

**Why this priority**: A contagem permite ao criador acompanhar o alcance do link sem exigir cadastro ou login.

**Independent Test**: Acessar um link ativo um número conhecido de vezes e consultar seu total, verificando que corresponde aos acessos contabilizados.

**Acceptance Scenarios**:

1. **Given** um link existente, **When** o criador consulta sua contagem, **Then** recebe o total de acessos daquele link.
2. **Given** um link com acessos contabilizados, **When** o criador consulta a contagem repetidamente sem novos acessos, **Then** o total não diminui nem muda.
3. **Given** um link expirado, **When** o criador consulta sua contagem, **Then** recebe o total acumulado até a expiração, sem incluir tentativas de acesso posteriores.
4. **Given** uma pessoa que conhece o código curto, **When** ela consulta a contagem, **Then** recebe o total sem precisar provar que criou o link.

### Edge Cases

- Um código personalizado com menos de 4 ou mais de 20 caracteres, ou com caracteres fora do alfabeto permitido, deve ser rejeitado.
- Uma URL com exatamente 2048 caracteres é válida se tiver formato e esquema permitidos; uma URL com 2049 caracteres é rejeitada.
- URLs com esquema diferente de http ou https, sem esquema, ou malformadas são rejeitadas.
- Um código aleatório que coincida com um código já existente não pode substituir nem duplicar esse link; a criação deve gerar outro código.
- Uma data de expiração igual ao momento atual ou anterior deve ser rejeitada na criação.
- No instante da expiração e depois dele, o link não redireciona e tentativas não alteram a contagem.
- A contagem de acessos acumulada deve permanecer disponível após reinício e nunca pode ser reduzida por consultas ou tentativas inválidas.
- Uma colisão concorrente na criação não pode fazer com que dois links compartilhem o mesmo código.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O sistema MUST permitir que qualquer pessoa crie um link curto informando uma URL de destino, sem exigir cadastro ou login.
- **FR-002**: O sistema MUST gerar automaticamente um código de exatamente 7 caracteres do alfabeto `23456789ABCDEFGHJKMNPQRSTUVWXYZ`.
- **FR-003**: O sistema MUST aceitar código personalizado do mesmo alfabeto, `23456789ABCDEFGHJKMNPQRSTUVWXYZ`, com comprimento entre 4 e 20 caracteres, inclusive; maiúsculas e minúsculas devem ser tratadas como equivalentes.
- **FR-004**: O sistema MUST garantir que cada código seja único em todo o sistema; uma tentativa de usar código personalizado já existente deve ser recusada, e uma colisão de código gerado automaticamente deve resultar em nova tentativa de geração.
- **FR-005**: O sistema MUST validar que a URL de destino seja absoluta, use http ou https e tenha no máximo 2048 caracteres.
- **FR-006**: O sistema MUST permitir ao criador definir opcionalmente uma data e hora de expiração futura para o link.
- **FR-007**: O sistema MUST redirecionar cada acesso a um link existente e não expirado para seu destino e contabilizar esse acesso uma única vez.
- **FR-008**: O sistema MUST recusar o redirecionamento de links inexistentes ou expirados; tentativas para links expirados não devem aumentar a contagem.
- **FR-009**: O sistema MUST permitir que qualquer pessoa que conheça o código curto consulte o total de acessos do link sem exigir cadastro, login ou outra credencial.
- **FR-010**: O total de acessos de um link MUST ser monotônico: consultas e acessos não elegíveis não podem diminuí-lo, e apenas acessos válidos podem aumentá-lo.
- **FR-011**: O sistema MUST conservar links, destinos, datas de expiração e totais de acesso após reinicializações.
- **FR-012**: O sistema MUST comunicar claramente erros de validação, códigos já utilizados e links inexistentes ou expirados.
- **FR-013**: O sistema MUST impedir a alteração do destino de um link após sua criação.
- **FR-014**: O sistema MUST NOT exigir desafio de verificação humana nem impor um limite de frequência dedicado para criação de links nesta versão.

### Key Entities *(include if feature involves data)*

- **Link curto**: representa a associação imutável entre um código único e uma URL de destino; inclui a data de expiração opcional e o total acumulado de acessos.
- **Acesso válido**: representa uma abertura de um link existente e não expirado que resulta em redirecionamento e soma uma unidade ao total do link.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Em testes de criação, 100% dos links criados sem código personalizado recebem códigos de exatamente 7 caracteres do alfabeto permitido, sem caracteres visualmente ambíguos.
- **SC-002**: Em testes de validação, 100% das URLs http/https válidas com até 2048 caracteres são aceitas, e URLs inválidas, com outros esquemas ou acima do limite são rejeitadas.
- **SC-003**: Em uma sequência de 100 acessos válidos ao mesmo link ativo, a consulta retorna exatamente 100 acessos; consultas e tentativas a links expirados não aumentam nem reduzem esse total.
- **SC-004**: Após reiniciar a aplicação, 100% dos links de teste mantêm seu destino, sua validade conforme expiração e a contagem previamente acumulada.
- **SC-005**: Pelo menos 90% dos participantes de um teste de usabilidade conseguem criar um link curto, compartilhá-lo e encontrar sua contagem de acessos sem assistência.

## Assumptions

- Códigos gerados e personalizados usam o alfabeto `23456789ABCDEFGHJKMNPQRSTUVWXYZ`, que exclui `0`, `1`, `I`, `L` e `O`; códigos são normalizados sem diferenciar maiúsculas de minúsculas.
- Códigos não diferenciam maiúsculas de minúsculas para validação de unicidade e busca, evitando códigos visualmente ambíguos; o código exibido mantém a forma escolhida pelo criador.
- A data de expiração representa um instante absoluto; o link é considerado expirado quando o instante atual é igual ou posterior à expiração.
- Qualquer pessoa que conheça o código curto pode consultar a contagem; não há propriedade autenticada nem privacidade de contagem.
- Cada requisição que efetivamente redireciona um link ativo conta como um acesso, incluindo acessos repetidos pela mesma pessoa.
- Rejeitar uma URL ou código inválido não cria registro. Mensagens de erro devem ser apresentadas em português.
- Não há meta formal de tempo de resposta para criação, redirecionamento ou consulta da contagem.
- Não serão adicionadas proteções específicas contra abuso de criação anônima nesta versão.
- Desempenho, domínio personalizado, análise geográfica, cadastro, login e alteração do destino não fazem parte desta versão.
