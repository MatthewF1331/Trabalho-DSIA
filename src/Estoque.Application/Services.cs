using Estoque.Domain;

namespace Estoque.Application;

public class CategoriaService(ICategoriaRepository categorias)
{
    public Task<List<Categoria>> ListarAsync() => categorias.ListarAsync();
    public async Task<Categoria> BuscarAsync(int id) => await categorias.BuscarAsync(id)
        ?? throw new NaoEncontradoException("Categoria não encontrada.");

    public async Task<Categoria> SalvarAsync(int? id, CategoriaInput input)
    {
        var categoria = id.HasValue ? await BuscarAsync(id.Value) : new Categoria();
        if (string.IsNullOrWhiteSpace(input.Nome) || input.Nome.Trim().Length > 100)
            throw new RegraNegocioException("O nome deve conter de 1 a 100 caracteres.");
        if (string.IsNullOrWhiteSpace(input.Descricao) || input.Descricao.Trim().Length > 300)
            throw new RegraNegocioException("A descrição deve conter de 1 a 300 caracteres.");
        if (input.LimiteEstoque < 0)
            throw new RegraNegocioException("O limite de estoque não pode ser negativo.");
        if (id.HasValue && await categorias.PossuiEstoqueAcimaAsync(id.Value, input.LimiteEstoque))
            throw new RegraNegocioException("Existem produtos com quantidade superior ao novo limite.");
        categoria.Nome = input.Nome.Trim();
        categoria.Descricao = input.Descricao.Trim();
        categoria.LimiteEstoque = input.LimiteEstoque;
        if (id.HasValue) await categorias.AtualizarAsync(categoria);
        else await categorias.AdicionarAsync(categoria);
        return categoria;
    }

    public async Task ExcluirAsync(int id)
    {
        var categoria = await BuscarAsync(id);
        if (await categorias.PossuiProdutosAsync(id))
            throw new RegraNegocioException("Não é possível excluir uma categoria com produtos vinculados.");
        await categorias.ExcluirAsync(categoria);
    }
}

public class ProdutoService(IProdutoRepository produtos, ICategoriaRepository categorias)
{
    private static ProdutoOutput Mapear(Produto p) => new(p.Id, p.Nome, p.Preco, p.Quantidade, p.CategoriaId, p.Categoria.Nome);
    public async Task<List<ProdutoOutput>> ListarAsync() => (await produtos.ListarAsync()).Select(Mapear).ToList();
    public async Task<ProdutoOutput> BuscarAsync(int id) => Mapear(await ObterAsync(id));
    private async Task<Produto> ObterAsync(int id) => await produtos.BuscarAsync(id)
        ?? throw new NaoEncontradoException("Produto não encontrado.");

    public async Task<ProdutoOutput> SalvarAsync(int? id, ProdutoInput input)
    {
        var produto = id.HasValue ? await ObterAsync(id.Value) : new Produto();
        if (string.IsNullOrWhiteSpace(input.Nome) || input.Nome.Trim().Length > 100)
            throw new RegraNegocioException("O nome deve conter de 1 a 100 caracteres.");
        if (input.Preco < 0 || input.Preco > 9999999999.99m || decimal.Round(input.Preco, 2) != input.Preco)
            throw new RegraNegocioException("O preço deve ser positivo ou zero, com no máximo duas casas decimais e até 9999999999,99.");
        if (input.Quantidade < 0)
            throw new RegraNegocioException("A quantidade não pode ser negativa.");
        var categoria = await categorias.BuscarAsync(input.CategoriaId)
            ?? throw new RegraNegocioException("A categoria informada não existe.");
        if (input.Quantidade > categoria.LimiteEstoque)
            throw new RegraNegocioException("A quantidade excede o limite de unidades por produto da categoria.");
        produto.Nome = input.Nome.Trim();
        produto.Preco = input.Preco;
        produto.Quantidade = input.Quantidade;
        produto.CategoriaId = categoria.Id;
        produto.Categoria = categoria;
        if (id.HasValue) await produtos.AtualizarAsync(produto);
        else await produtos.AdicionarAsync(produto);
        return Mapear(produto);
    }

    public async Task ExcluirAsync(int id) => await produtos.ExcluirAsync(await ObterAsync(id));
}
