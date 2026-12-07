namespace Estoque.Domain;

public class Categoria
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Descricao { get; set; } = "";
    public DateOnly DataCadastro { get; set; }
    public ICollection<Produto> Produtos { get; set; } = new List<Produto>();
}

public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
    public int Quantidade { get; set; }
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;
}
