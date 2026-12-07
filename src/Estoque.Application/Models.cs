using System.ComponentModel.DataAnnotations;

namespace Estoque.Application;

public class CategoriaInput
{
    [Required(ErrorMessage = "Informe o nome."), StringLength(100)]
    public string Nome { get; set; } = "";
    [Required(ErrorMessage = "Informe a descrição."), StringLength(300)]
    [Display(Name = "Descrição")]
    public string Descricao { get; set; } = "";
    [Range(0, int.MaxValue, ErrorMessage = "O limite deve ser zero ou positivo.")]
    [Display(Name = "Limite de unidades por produto")]
    public int LimiteEstoque { get; set; }
}

public class ProdutoInput
{
    [Required(ErrorMessage = "Informe o nome."), StringLength(100)]
    public string Nome { get; set; } = "";
    [Display(Name = "Preço (R$)")]
    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Informe um preço entre 0 e 9999999999,99.")]
    public decimal Preco { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "A quantidade não pode ser negativa.")]
    public int Quantidade { get; set; }
    [Display(Name = "Categoria"), Range(1, int.MaxValue, ErrorMessage = "Selecione uma categoria.")]
    public int CategoriaId { get; set; }
}

public record ProdutoOutput(int Id, string Nome, decimal Preco, int Quantidade, int CategoriaId, string CategoriaNome);
