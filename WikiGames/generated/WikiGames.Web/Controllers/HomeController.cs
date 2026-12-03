using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;
using WikiGames.Web.Utils.Paginas;
using WikiGames.Web.ViewModels;
using WikiGames.Web.ViewModels.Paginas;

namespace WikiGames.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _unitOfWorkFactory;

    public HomeController(WikiGames.Application.Abstractions.IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    /// <summary>
    /// Página principal WikiGames (index.html): videojuegos aprobados con búsqueda por título,
    /// orden (popular / valorado / recientes) y filtro por categoría (incluye subcategorías). Pública.
    /// </summary>
    public async Task<IActionResult> Index(string? q, string? orden, int? categoria)
    {
        await using var unitOfWork = _unitOfWorkFactory.Create();
        var categorias = await unitOfWork.CategoriaRepository.ReadAllAsync();
        var filtro = q?.Trim();
        if (categorias.All(c => c.Id != categoria)) categoria = null;

        orden = orden is InicioViewModel.OrdenValorado or InicioViewModel.OrdenRecientes ? orden : InicioViewModel.OrdenPopular;
        var videojuegos = await new VideojuegoService(unitOfWork).BuscarAsync(filtro, categoria, orden switch
        {
            InicioViewModel.OrdenValorado => OrdenVideojuegos.Valorado,
            InicioViewModel.OrdenRecientes => OrdenVideojuegos.Recientes,
            _ => OrdenVideojuegos.Popular,
        });

        return View("Inicio", new InicioViewModel
        {
            Q = filtro,
            Orden = orden,
            Categoria = categoria,
            Categorias = WikiGamesPaginas.ArbolCategorias(categorias),
            Videojuegos = videojuegos.Select(VideojuegoAssembler.ToViewModel).ToList(),
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
