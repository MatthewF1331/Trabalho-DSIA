using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Estoque.Application;
using Estoque.Domain;
using Estoque.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Estoque.Tests;

public class FluxoCompletoTests
{
    [Fact]
    public async Task CrudMvcApiRegrasEMigrationsFuncionamNoPostgreSql()
    {
        // Um banco exclusivo por execução; nunca apaga o banco da aplicação.
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("ESTOQUE_TEST_CONNECTION") ??
            "Host=localhost;Port=5432;Username=postgres;Password=postgres")
        { Database = "estoque_test_" + Guid.NewGuid().ToString("N") };
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:Estoque"] = connection.ConnectionString })));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EstoqueDbContext>();
        try
        {
            await db.Database.MigrateAsync();
            Assert.Single(await db.Database.GetAppliedMigrationsAsync());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Empty((await client.GetFromJsonAsync<List<ProdutoOutput>>("/api/produtos"))!);

            // MVC: cadastro, edição, mensagens, antiforgery e seleção da categoria.
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Categorias")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/Categorias/Criar",
                new FormUrlEncodedContent(new Dictionary<string,string> { ["Nome"] = "Sem token" }))).StatusCode);
            var categoriaForm = new Dictionary<string,string>
            { ["Nome"] = "Papelaria", ["Descricao"] = "Materiais escolares", ["LimiteEstoque"] = "100" };
            var response = await PostForm(client, "/Categorias/Criar", categoriaForm);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var categoria = await db.Categorias.AsNoTracking().SingleAsync();
            categoriaForm["Descricao"] = "Papelaria e escritório";
            Assert.Equal(HttpStatusCode.Redirect, (await PostForm(client, $"/Categorias/Editar/{categoria.Id}", categoriaForm)).StatusCode);
            var produtoForm = new Dictionary<string,string>
            { ["Nome"] = "Caneta", ["Preco"] = "2,50", ["Quantidade"] = "5", ["CategoriaId"] = categoria.Id.ToString() };
            Assert.Contains("Papelaria", await client.GetStringAsync("/Produtos/Criar"));
            Assert.Equal(HttpStatusCode.Redirect, (await PostForm(client, "/Produtos/Criar", produtoForm)).StatusCode);
            var produtoMvc = await db.Produtos.AsNoTracking().SingleAsync();
            Assert.Equal(2.50m, produtoMvc.Preco);
            produtoForm["Preco"] = "3,75";
            Assert.Equal(HttpStatusCode.Redirect, (await PostForm(client, $"/Produtos/Editar/{produtoMvc.Id}", produtoForm)).StatusCode);
            Assert.Contains("Papelaria", await client.GetStringAsync("/Produtos"));
            var bloqueio = await PostForm(client, $"/Categorias/Excluir/{categoria.Id}", new());
            Assert.Equal(HttpStatusCode.OK, bloqueio.StatusCode);
            Assert.Contains("produtos vinculados", WebUtility.HtmlDecode(await bloqueio.Content.ReadAsStringAsync()));
            categoriaForm["LimiteEstoque"] = "1";
            Assert.Contains("superior ao novo limite", WebUtility.HtmlDecode(await (await PostForm(client, $"/Categorias/Editar/{categoria.Id}", categoriaForm)).Content.ReadAsStringAsync()));
            Assert.Equal(HttpStatusCode.Redirect, (await PostForm(client, $"/Produtos/Excluir/{produtoMvc.Id}", new())).StatusCode);

            // API: persistência, cabeçalho Location, corpo JSON, atualização e erros.
            var input = new ProdutoInput { Nome = "Caderno", Preco = 29.90m, Quantidade = 10, CategoriaId = categoria.Id };
            response = await client.PostAsJsonAsync("/api/produtos", input);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var criado = (await response.Content.ReadFromJsonAsync<ProdutoOutput>())!;
            Assert.Equal("Papelaria", criado.CategoriaNome);
            Assert.EndsWith($"/api/Produtos/{criado.Id}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(response.Headers.Location)).StatusCode);
            input.Preco = 34.90m;
            input.Quantidade = 15;
            response = await client.PutAsJsonAsync($"/api/produtos/{criado.Id}", input);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(34.90m, (await response.Content.ReadFromJsonAsync<ProdutoOutput>())!.Preco);
            Assert.Equal(34.90m, (await db.Produtos.AsNoTracking().SingleAsync()).Preco);
            foreach (var invalido in new[]
            {
                new ProdutoInput { Nome = "Teste", Preco = -1, Quantidade = 1, CategoriaId = categoria.Id },
                new ProdutoInput { Nome = "Teste", Preco = 1, Quantidade = -1, CategoriaId = categoria.Id },
                new ProdutoInput { Nome = "Teste", Preco = 1.999m, Quantidade = 1, CategoriaId = categoria.Id },
                new ProdutoInput { Nome = "Teste", Preco = 1, Quantidade = 101, CategoriaId = categoria.Id },
                new ProdutoInput { Nome = "Teste", Preco = 1, Quantidade = 1, CategoriaId = int.MaxValue },
                new ProdutoInput { Nome = " ", Preco = 1, Quantidade = 1, CategoriaId = categoria.Id }
            })
            {
                Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/produtos", invalido)).StatusCode);
                Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/produtos/{criado.Id}", invalido)).StatusCode);
            }
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/produtos/2147483647")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync("/api/produtos/2147483647", input)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/produtos/2147483647")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Produtos/Editar/2147483647")).StatusCode);

            // Chamada direta aos serviços comprova regras fora dos controllers.
            var categorias = scope.ServiceProvider.GetRequiredService<CategoriaService>();
            var produtos = scope.ServiceProvider.GetRequiredService<ProdutoService>();
            await Assert.ThrowsAsync<RegraNegocioException>(() => categorias.ExcluirAsync(categoria.Id));
            await Assert.ThrowsAsync<RegraNegocioException>(() => produtos.SalvarAsync(null,
                new ProdutoInput { Nome = "Inválido", Preco = -1, Quantidade = 0, CategoriaId = categoria.Id }));
            await Assert.ThrowsAsync<RegraNegocioException>(() => produtos.SalvarAsync(null,
                new ProdutoInput { Nome = "Inválido", Preco = 1, Quantidade = -1, CategoriaId = categoria.Id }));
            await Assert.ThrowsAsync<RegraNegocioException>(() => categorias.SalvarAsync(null,
                new CategoriaInput { Nome = "Inválida", Descricao = "Teste", LimiteEstoque = -1 }));

            Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"/api/produtos/{criado.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/produtos/{criado.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.Redirect, (await PostForm(client, $"/Categorias/Excluir/{categoria.Id}", new())).StatusCode);
            Assert.Empty(await db.Categorias.AsNoTracking().ToListAsync());
            Assert.Empty(await db.Produtos.AsNoTracking().ToListAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private static async Task<HttpResponseMessage> PostForm(HttpClient client, string path, Dictionary<string,string> values)
    {
        var html = await client.GetStringAsync(path);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(token);
        var form = new Dictionary<string,string>(values) { ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token) };
        return await client.PostAsync(path, new FormUrlEncodedContent(form));
    }
}
