using Estoque.Application;
using Estoque.Domain;
using Estoque.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Localization;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<EstoqueDbContext>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Estoque")));
builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
builder.Services.AddScoped<IProdutoRepository, ProdutoRepository>();
builder.Services.AddScoped<CategoriaService>();
builder.Services.AddScoped<ProdutoService>();
var app = builder.Build();
app.UseExceptionHandler("/Erro");
var cultura = new CultureInfo("pt-BR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = [cultura], SupportedUICultures = [cultura]
});
app.UseStaticFiles();
app.UseRouting();
app.MapControllers();
app.MapControllerRoute("default", "{controller=Produtos}/{action=Index}/{id?}");
app.Run();
public partial class Program { }
