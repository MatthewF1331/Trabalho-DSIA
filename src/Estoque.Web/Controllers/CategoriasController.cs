using Estoque.Application;
using Estoque.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Estoque.Web.Controllers;

public class CategoriasController(CategoriaService service) : Controller
{
    
    public async Task<IActionResult> Index() => View(await service.ListarAsync());
    public async Task<IActionResult> Criar()
    {
        await Task.CompletedTask;
        return View(new CategoriaInput());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(CategoriaInput input)
    {
        if (ModelState.IsValid)
        {
            try { await service.SalvarAsync(null, input); TempData["Sucesso"] = "Cadastro realizado."; return RedirectToAction(nameof(Index)); }
            catch (RegraNegocioException ex) { ModelState.AddModelError("", ex.Message); }
        }
        
        return View(input);
    }
    public async Task<IActionResult> Editar(int id)
    {
        try
        {
            var registro = await service.BuscarAsync(id);
            ViewBag.Id = id;
            
            return View(new CategoriaInput { Nome = registro.Nome, Descricao = registro.Descricao, LimiteEstoque = registro.LimiteEstoque });
        }
        catch (NaoEncontradoException) { return NotFound(); }
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, CategoriaInput input)
    {
        if (ModelState.IsValid)
        {
            try { await service.SalvarAsync(id, input); TempData["Sucesso"] = "Alterações salvas."; return RedirectToAction(nameof(Index)); }
            catch (NaoEncontradoException) { return NotFound(); }
            catch (RegraNegocioException ex) { ModelState.AddModelError("", ex.Message); }
        }
        ViewBag.Id = id;
        
        return View(input);
    }
    public async Task<IActionResult> Excluir(int id)
    {
        try { return View(await service.BuscarAsync(id)); }
        catch (NaoEncontradoException) { return NotFound(); }
    }
    [HttpPost, ActionName("Excluir"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarExclusao(int id)
    {
        try { await service.ExcluirAsync(id); TempData["Sucesso"] = "Registro excluído."; return RedirectToAction(nameof(Index)); }
        catch (NaoEncontradoException) { return NotFound(); }
        catch (RegraNegocioException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(await service.BuscarAsync(id));
        }
    }
}
