using Estoque.Application;
using Estoque.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Estoque.Web.Controllers.Api;

public class ApiExceptionFilter : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            NaoEncontradoException => 404,
            RegraNegocioException => 400,
            _ => 0
        };
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status, Title = status == 404 ? "Registro não encontrado" : "Regra de negócio violada",
            Detail = context.Exception.Message
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}

[ApiController]
[Route("api/[controller]")]
[ApiExceptionFilter]
public class ProdutosController(ProdutoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProdutoOutput>>> Get() => Ok(await service.ListarAsync());
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProdutoOutput>> Get(int id) => Ok(await service.BuscarAsync(id));
    [HttpPost]
    public async Task<ActionResult<ProdutoOutput>> Post(ProdutoInput input)
    {
        var produto = await service.SalvarAsync(null, input);
        return CreatedAtAction(nameof(Get), new { id = produto.Id }, produto);
    }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProdutoOutput>> Put(int id, ProdutoInput input) => Ok(await service.SalvarAsync(id, input));
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await service.ExcluirAsync(id);
        return Ok(new { mensagem = "Produto excluído com sucesso." });
    }
}
