# Estoque de Loja - DSIA I

**Integrante:** Matheus Ferreira Rocha Oliveira  
**Disciplina:** Desenvolvimento de Sistemas de Informação Avançado I  
**Domínio escolhido:** estoque de loja, com Categoria (1) e Produto (N).

Aplicação C# / ASP.NET Core MVC (.NET 8), com Views Razor, API REST, Entity Framework Core Code-First e PostgreSQL. A interface está em português e utiliza formatação monetária brasileira.

## Pré-requisitos

- SDK do .NET 8 (somente o runtime não é suficiente).
- PostgreSQL 16 ou Docker Desktop em execução para usar o `compose.yaml`.
- Execute os comandos abaixo na raiz do repositório.

## Executar

1. Suba o banco local:

   ```sh
   docker compose up -d --wait
   ```

   Se já tiver PostgreSQL instalado, crie um banco `trabalho_dotnet` e ajuste `ConnectionStrings:Estoque` em `src/Estoque.Web/appsettings.json`. A configuração padrão usa `localhost:5432`, usuário `postgres` e senha **apenas de desenvolvimento** `postgres`. Não utilize credenciais reais no repositório. É possível sobrescrever pela variável de ambiente `ConnectionStrings__Estoque`.

2. Restaure os pacotes e a ferramenta local de migrations:

   ```sh
   dotnet restore Estoque.sln
   dotnet tool restore
   ```

3. Aplique a migration versionada (cria as tabelas e o relacionamento):

   ```sh
   dotnet ef database update --project src/Estoque.Infrastructure --startup-project src/Estoque.Web
   ```

4. Inicie a aplicação:

   ```sh
   dotnet run --project src/Estoque.Web
   ```

5. Abra http://localhost:5080. Cadastre primeiro uma categoria em **Categorias**, por exemplo `Papelaria`, descrição `Materiais escolares`, limite `100`. Depois cadastre produtos vinculados a ela. O banco começa vazio.

No formulário web, informe preços com vírgula (`29,90`). Nos exemplos JSON, use ponto (`29.90`). O limite da categoria é aplicado à quantidade **de cada produto**, não à soma da categoria.

Para parar o banco Docker, use `docker compose stop`. Os dados permanecem no volume.

### SDK instalado localmente nesta máquina

Para abrir diretamente no ambiente já preparado, execute `./iniciar-local.ps1` no PowerShell, na raiz do projeto, e acesse http://localhost:5080. Esse script usa o SDK e o PostgreSQL locais quando disponíveis, aplica as migrations e inicia o servidor. O PostgreSQL local foi instalado em `%LOCALAPPDATA%\DSIA\postgres` e os dados ficam em `%LOCALAPPDATA%\DSIA\pgdata`. Ele escuta apenas em `127.0.0.1:5432`. Não inicie simultaneamente o banco Docker na mesma porta.

Para parar essa instância de PostgreSQL, após encerrar a aplicação com Ctrl+C:

```powershell
& "$env:LOCALAPPDATA\DSIA\postgres\pgsql\bin\pg_ctl.exe" -D "$env:LOCALAPPDATA\DSIA\pgdata" -m fast stop
```

O SDK utilizado na validação está em `%LOCALAPPDATA%\DSIA\dotnet`. Se `dotnet --list-sdks` não mostrar um SDK, antes dos comandos acima execute no PowerShell:

```powershell
$env:DOTNET_ROOT = "$env:LOCALAPPDATA\DSIA\dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
```

## Arquitetura e entidades

```text
Estoque.sln
src/
  Estoque.Domain/          Entidades, interfaces IRepository e exceções
  Estoque.Application/     Serviços, regras de negócio e modelos de entrada/saída
  Estoque.Infrastructure/  DbContext, mapeamentos, repositórios e migrations
  Estoque.Web/             Controllers MVC/API, Views Razor e CSS
```

Dependências: Application → Domain; Infrastructure → Domain; Web → Application e Infrastructure. Domain não referencia nenhum outro projeto. A injeção de dependência está configurada em `Program.cs`; os controllers acessam os serviços e os serviços utilizam interfaces de repositórios.

São exatamente **duas entidades**. Categoria tem cinco propriedades, contando a navegação: `Id`, `Nome`, `Descricao`, `LimiteEstoque`, `Produtos`. Produto tem seis: `Id`, `Nome`, `Preco`, `Quantidade`, `CategoriaId`, `Categoria`. Os modelos de formulário e de resposta não são entidades persistidas.

A FK `Produto.CategoriaId` e as navegações configuram o relacionamento 1:N. A listagem de produtos carrega a categoria com `.Include(p => p.Categoria)` e os formulários usam `SelectList`. A exclusão da categoria usa `DeleteBehavior.Restrict`. Preços são persistidos como `numeric(12,2)`.

## Regras de negócio na camada Application

1. Impedir exclusão de categoria que possui produtos.
2. Impedir preço ou quantidade negativos. O preço admite no máximo duas casas decimais e valor até `9999999999.99`.
3. Impedir produto associado a categoria inexistente.
4. Impedir quantidade superior ao limite de estoque por produto da categoria.
5. Impedir redução do limite da categoria abaixo de quantidades já cadastradas.
6. Exigir nome e descrição dentro dos limites definidos, inclusive quando os serviços são chamados fora dos controllers.

As violações lançam `RegraNegocioException`. As telas exibem mensagens de validação; a API retorna 400 com detalhes. Registros inexistentes lançam `NaoEncontradoException` e retornam 404. As validações são executadas tanto na criação quanto na edição. Formulários de alteração/exclusão usam POST com proteção antifalsificação.

## API REST

| Método | Rota | Resultado |
| --- | --- | --- |
| GET | `/api/produtos` | 200 e lista JSON (inclusive vazia) |
| GET | `/api/produtos/{id}` | 200 ou 404 |
| POST | `/api/produtos` | 201, produto criado e cabeçalho Location; 400 para entrada inválida |
| PUT | `/api/produtos/{id}` | 200 e produto atualizado; 400 ou 404 |
| DELETE | `/api/produtos/{id}` | 200 e confirmação; 404 se inexistente |

O controller usa `[ApiController]` e `[Route("api/[controller]")]`. DTOs de resposta incluem o nome da categoria e evitam ciclos de serialização. Categoria possui CRUD MVC; a API da entidade pai é opcional no enunciado e não é necessária para este projeto.

### POST pronto

Cadastre antes a categoria pela interface. Substitua `categoriaId` pelo ID real (visível no endereço ao editar a categoria). Com limite de pelo menos 15 unidades:

```http
POST http://localhost:5080/api/produtos
Content-Type: application/json

{
  "nome": "Caderno universitário",
  "preco": 29.90,
  "quantidade": 10,
  "categoriaId": 1
}
```

### PUT pronto

Substitua o ID da URL pelo retornado no POST:

```http
PUT http://localhost:5080/api/produtos/1
Content-Type: application/json

{
  "nome": "Caderno universitário 200 folhas",
  "preco": 34.90,
  "quantidade": 15,
  "categoriaId": 1
}
```

O arquivo `requests.http` contém as cinco operações e um exemplo inválido. Pode ser aberto em um cliente compatível com arquivos HTTP; os mesmos métodos, URLs e corpos podem ser usados no Postman.

## Conferência do enunciado

| Requisito | Implementação |
| --- | --- |
| Solução .sln e quatro projetos distintos | `Estoque.sln` e `src/` |
| Domain sem dependências de outros projetos | `Estoque.Domain.csproj` |
| Duas entidades, 4 a 6 propriedades, relação 1:N | `Entities.cs` |
| PostgreSQL, EF Core, Code-First, migrations | `EstoqueDbContext.cs` e `Migrations/` |
| Repository Pattern | Interfaces em Domain; implementações em Infrastructure |
| Pelo menos duas regras em serviços | `Estoque.Application/Services.cs` |
| CRUD MVC completo das duas entidades | Controllers `Categorias`/`Produtos` e respectivas Views |
| Razor com Tag Helpers, Include e SelectList | Views, `ProdutoRepository` e `ProdutosController` |
| API REST da entidade filha e códigos HTTP | `Controllers/Api/ProdutosController.cs` |
| Identificação, comandos e payloads | Este README e `requests.http` |

## Testes e validação

Com o PostgreSQL em execução e o SDK configurado:

```sh
dotnet build Estoque.sln
dotnet test Estoque.sln
dotnet ef migrations has-pending-model-changes --project src/Estoque.Infrastructure --startup-project src/Estoque.Web
```

O projeto adicional `tests/Estoque.Tests` não é uma camada da aplicação. Seu teste de integração cria um banco PostgreSQL exclusivo (`estoque_test_<identificador>`), aplica as migrations, exercita o CRUD MVC das duas entidades, a API, as regras de negócio, a proteção antifalsificação e a conversão de preços pt-BR. Ao terminar, remove somente esse banco de teste. O usuário de conexão precisa poder criar bancos. Para outra conexão, configure `ESTOQUE_TEST_CONNECTION` (o nome do banco é sempre substituído por um identificador de teste).

Validação realizada: compilação sem erros ou avisos; teste de integração aprovado com PostgreSQL real; modelo sem alterações pendentes em relação à migration; navegação em Chrome com cadastro e exclusão das duas entidades, preço `29,90`, seleção de categoria e formulário em largura de 390 px. Os registros temporários usados na conferência visual foram removidos.

## Referências técnicas

- [Provider PostgreSQL do EF Core (Npgsql)](https://www.npgsql.org/efcore/)
- [Configuração do DbContext (Microsoft)](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/)

## Entrega

O enunciado solicita o **link de um repositório GitHub/GitLab**, contendo o código e este README na raiz. Os arquivos locais precisam ser enviados ao repositório escolhido; o link deve ser entregue no ambiente da disciplina.

O repositório Git local já está inicializado. Depois de criar um repositório vazio no GitHub/GitLab, sem README automático, substitua a URL abaixo e publique:

```sh
git remote add origin https://github.com/SEU_USUARIO/DSIA.git
git push -u origin main
```
