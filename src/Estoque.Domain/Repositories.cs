namespace Estoque.Domain;

public interface IRepository<T> where T : class
{
    Task<List<T>> ListarAsync();
    Task<T?> BuscarAsync(int id);
    Task AdicionarAsync(T entidade);
    Task AtualizarAsync(T entidade);
    Task ExcluirAsync(T entidade);
}

public interface ICategoriaRepository : IRepository<Categoria>
{
    Task<bool> PossuiProdutosAsync(int id);
    Task<bool> PossuiEstoqueAcimaAsync(int id, int limite);
}

public interface IProdutoRepository : IRepository<Produto> { }

public class RegraNegocioException(string mensagem) : Exception(mensagem) { }
public class NaoEncontradoException(string mensagem) : Exception(mensagem) { }
