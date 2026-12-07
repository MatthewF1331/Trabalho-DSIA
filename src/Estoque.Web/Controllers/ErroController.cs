using Microsoft.AspNetCore.Mvc;

namespace Estoque.Web.Controllers;
public class ErroController : Controller
{
    [Route("/Erro")]
    public IActionResult Index()
    {
        Response.StatusCode = 500;
        if (HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>()?.Path.StartsWith("/api/") == true)
            return Problem("Não foi possível concluir a operação. Verifique a conexão com o banco de dados.");
        return View();
    }
}
