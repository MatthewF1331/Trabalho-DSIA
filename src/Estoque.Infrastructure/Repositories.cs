using Estoque.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Estoque.Infrastructure;

public abstract class Repository<T>(EstoqueDbContext db) : IRepository<T> where T : class
{
    protected EstoqueDbContext Db => db;
    protected abstract IQueryable<T> Consulta { get; }
    public Task<List<T>> ListarAsync() => Consulta.ToListAsync();
    public abstract Task<T?> BuscarAsync(int id);
    public async Task AdicionarAsync(T entidade) { db.Add(entidade); await SalvarAsync(); }
    public Task AtualizarAsync(T entidade) => SalvarAsync();
    public async Task ExcluirAsync(T entidade) { db.Remove(entidade); await SalvarAsync(); }
    private async Task SalvarAsync()
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new NaoEncontradoException("O registro foi removido por outra operação."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        { throw new RegraNegocioException("A operação viola um vínculo entre categoria e produto. Atualize a página e confira os registros."); }
    }
}

public class CategoriaRepository(EstoqueDbContext db) : Repository<Categoria>(db), ICategoriaRepository
{
    protected override IQueryable<Categoria> Consulta => Db.Categorias.OrderBy(c => c.Nome).ThenBy(c => c.Id);
    public override Task<Categoria?> BuscarAsync(int id) => Consulta.FirstOrDefaultAsync(c => c.Id == id);
    public Task<bool> PossuiProdutosAsync(int id) => Db.Produtos.AnyAsync(p => p.CategoriaId == id);
    public Task<bool> PossuiEstoqueAcimaAsync(int id, int limite) => Db.Produtos.AnyAsync(p => p.CategoriaId == id && p.Quantidade > limite);
}

public class ProdutoRepository(EstoqueDbContext db) : Repository<Produto>(db), IProdutoRepository
{
    protected override IQueryable<Produto> Consulta => Db.Produtos.Include(p => p.Categoria).OrderBy(p => p.Nome).ThenBy(p => p.Id);
    public override Task<Produto?> BuscarAsync(int id) => Consulta.FirstOrDefaultAsync(p => p.Id == id);
}
