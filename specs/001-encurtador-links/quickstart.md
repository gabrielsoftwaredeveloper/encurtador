# Quickstart: Encurtador de Links

Este roteiro valida criação, redirecionamento, contagem, expiração e persistência após reiniciar o serviço.

## Prerequisites

- .NET SDK 10.
- EF Core command-line tooling compatível com EF Core 10.
- As migrations SQLite do projeto aplicadas ao arquivo de banco configurado.

## Build and tests

```powershell
dotnet restore
dotnet test
```

Os testes unitários exercitam as regras do `LinkService` e do gerador real de códigos. Os testes de integração usam o pipeline HTTP real e um banco SQLite relacional; cobrem unicidade sob concorrência, 100 acessos concorrentes sem perda de incrementos, expiração, validação e persistência.

## Start the API

Configure o arquivo persistente SQLite, a origem pública usada para formar `shortUrl` e o endereço local:

```powershell
$env:Database__Provider = "Sqlite"
$env:ConnectionStrings__Links = "Data Source=links.db"
$env:Links__PublicBaseUrl = "http://localhost:5000"
$env:ASPNETCORE_URLS = "http://localhost:5000"
dotnet ef database update --project src/LinkShortener.Infrastructure --startup-project src/LinkShortener.Api
dotnet run --project src/LinkShortener.Api
```

Mantenha o serviço em execução e use outro terminal.

## Create, redirect, and read the count

Crie um link sem código personalizado:

```powershell
$created = Invoke-RestMethod `
  -Method Post `
  -Uri "http://localhost:5000/api/links" `
  -ContentType "application/json" `
  -Body '{"destinationUrl":"https://example.com"}'
$created
```

Resultado esperado: HTTP 201 e um `code` de 7 caracteres do alfabeto permitido, além de um `shortUrl`.

Faça um acesso sem seguir automaticamente o redirecionamento:

```powershell
curl.exe -i --max-redirs 0 $created.shortUrl
```

Resultado esperado: HTTP 302, `Location` igual à URL de destino e `Cache-Control: no-store`.

Consulte a contagem pública:

```powershell
Invoke-RestMethod "http://localhost:5000/api/links/$($created.code)/stats"
```

Resultado esperado: `accessCount` igual a `1`. Repetir um acesso 302 e consultar novamente aumenta o total em exatamente um.

## Validate rejected and expired links

- Enviar uma URL com esquema `ftp`, uma URL acima de 2048 caracteres, código personalizado fora do alfabeto/tamanho, ou código personalizado já usado deve retornar HTTP 400 com `ProblemDetails` em português. Uma URL HTTP(S) de exatamente 2048 caracteres é aceita; 2049 é rejeitada.
- Se não for possível alocar um código gerado único após as tentativas limitadas, a criação retorna HTTP 503 com `ProblemDetails` em português.
- Criar um link com expiração futura, acessá-lo antes da expiração e consultar a contagem. Após a expiração, a rota curta deve retornar HTTP 410, sem `Location`, e a contagem deve permanecer no total anterior.
- Consultar a contagem de um link expirado deve continuar retornando o total acumulado; consultar um código inexistente deve retornar HTTP 404.

## Verify persistence across restart

1. Crie um link, faça um acesso 302 e anote o código e a contagem.
2. Pare o processo da API normalmente.
3. Inicie novamente a API com a mesma connection string `Data Source=links.db`.
4. Consulte a contagem e faça outro acesso.

Resultado esperado: o destino, a validade e a contagem anterior continuam preservados; o novo acesso aumenta o total em um.
