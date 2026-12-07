
# Estoque de Loja - DSIA I

**Nome:** Matheus Ferreira Rocha Oliveira  
**Disciplina:** Desenvolvimento de Sistemas de Informação Avançado I  
**Domínio escolhido:** Estoque de Loja

## Sobre o projeto

Sistema de gerenciamento de estoque de uma loja, desenvolvido em C# com ASP.NET Core MVC, utilizando PostgreSQL para armazenamento dos dados.

A aplicação permite o cadastro, consulta, edição e exclusão de produtos e categorias, além de disponibilizar uma API REST para gerenciamento dos produtos.

## Tecnologias utilizadas

- C# / .NET 8
- ASP.NET Core MVC
- Razor Views
- Entity Framework Core (Code-First)
- PostgreSQL 16
- API REST
- Repository Pattern

## Arquitetura do projeto

O projeto foi desenvolvido utilizando arquitetura em camadas, separando as responsabilidades em quatro projetos:

```text
Estoque.sln
src/
├── Estoque.Domain
├── Estoque.Application
├── Estoque.Infrastructure
└── Estoque.Web
```

- **Domain:** entidades, interfaces dos repositórios e exceções.
- **Application:** serviços, validações e regras de negócio.
- **Infrastructure:** acesso ao banco de dados, DbContext, repositórios e migrations.
- **Web:** controllers MVC, Views Razor e endpoints da API REST.

A injeção de dependência é configurada no arquivo `Program.cs`.

## Entidades e relacionamento

O sistema possui duas entidades com relacionamento 1:N, em que uma categoria pode possuir vários produtos.

### Categoria (1)

- Id
- Nome
- Descricao
- DataCadastro
- Produtos

### Produto (N)

- Id
- Nome
- Preco
- Quantidade
- CategoriaId
- Categoria

O relacionamento é estabelecido pela chave estrangeira `CategoriaId`.

## Regras de negócio

As regras de negócio são implementadas na camada Application:

1. Impedir a exclusão de categorias que possuem produtos vinculados.
2. Impedir o cadastro de produtos com preço ou quantidade negativos.
3. Impedir o cadastro de categorias com data vazia ou futura.
4. Validar os campos obrigatórios e a existência da categoria vinculada ao produto.

Quando uma regra é violada, o sistema lança uma exceção tratada e apresenta uma mensagem ao usuário.

## Interface Web

A aplicação possui CRUD completo de categorias e produtos:

- Listagem;
- Cadastro;
- Edição;
- Exclusão.

A listagem de produtos apresenta o nome da categoria vinculada utilizando `.Include()`. Os formulários utilizam `SelectList` para selecionar a categoria do produto.

## Como executar

### Requisitos

- SDK do .NET 8 instalado;
- PostgreSQL 16 instalado e em execução.

### 1. Configurar o banco de dados

Crie um banco de dados chamado `trabalho_dotnet` no PostgreSQL.

Configure a string de conexão no arquivo:

`src/Estoque.Web/appsettings.json`

Configuração padrão de desenvolvimento:

```json
{
  "ConnectionStrings": {
    "Estoque": "Host=localhost;Port=5432;Database=trabalho_dotnet;Username=postgres;Password=postgres"
  }
}
```

Altere o usuário e a senha conforme sua configuração local. Não utilize credenciais reais no repositório.

### 2. Restaurar as dependências

Na raiz do projeto, execute:

```sh
dotnet restore Estoque.sln
dotnet tool restore
```

### 3. Executar as migrations

```sh
dotnet ef database update --project src/Estoque.Infrastructure --startup-project src/Estoque.Web
```

Esse comando cria as tabelas e configura o relacionamento entre as entidades.

### 4. Iniciar a aplicação

```sh
dotnet run --project src/Estoque.Web
```

Acesse a aplicação pelo endereço:

http://localhost:5080

O banco de dados começa vazio. Cadastre primeiro uma categoria e, posteriormente, os produtos vinculados a ela.

## API REST

A API permite realizar as operações de CRUD da entidade Produto.

| Método | Endpoint | Descrição | Retorno |
| --- | --- | --- | --- |
| GET | `/api/produtos` | Listar produtos | 200 |
| GET | `/api/produtos/{id}` | Buscar produto por ID | 200 ou 404 |
| POST | `/api/produtos` | Cadastrar produto | 201 ou 400 |
| PUT | `/api/produtos/{id}` | Atualizar produto | 200, 400 ou 404 |
| DELETE | `/api/produtos/{id}` | Excluir produto | 200 ou 404 |

### Exemplo de requisição POST

Cadastrar um novo produto:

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

**Retorno esperado:** 201 Created.

### Exemplo de requisição PUT

Atualizar um produto existente:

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

**Retorno esperado:** 200 OK.

Para executar os exemplos, é necessário cadastrar uma categoria e utilizar seu ID em `categoriaId`. Na requisição PUT, utilize o ID do produto cadastrado.

As requisições podem ser testadas pelo Postman ou pelo arquivo `requests.http`, disponível no repositório.

Na interface web, utilize vírgula para valores decimais (29,90). Nas requisições JSON, utilize ponto (29.90).

## Validação do projeto

Para verificar a compilação da solução:

```sh
dotnet build Estoque.sln
```

Para verificar se existem alterações pendentes nas migrations:

```sh
dotnet ef migrations has-pending-model-changes --project src/Estoque.Infrastructure --startup-project src/Estoque.Web
```
