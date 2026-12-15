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
    /// orden (popular / valorado / recientes), filtro por categoría (incluye subcategorías) y
    /// filtro por fecha de publicación: un año, un mes, un día o un rango entre dos fechas. Pública.
    /// </summary>
    /// <param name="fechaModo">"anio" | "mes" | "dia" | "rango"; vacío = cualquier fecha.</param>
    /// <param name="fecha">Día exacto. Sin fechaModo se interpreta como "dia" (enlaces antiguos).</param>
    public async Task<IActionResult> Index(string? q, string? orden, int? categoria,
        string? fechaModo, int? anio, int? mes, DateTime? fecha, DateTime? desde, DateTime? hasta)
    {
        await using var unitOfWork = _unitOfWorkFactory.Create();
        var categorias = await unitOfWork.CategoriaRepository.ReadAllAsync();
        var filtro = q?.Trim();
        if (categorias.All(c => c.Id != categoria)) categoria = null;

        orden = orden is InicioViewModel.OrdenValorado or InicioViewModel.OrdenRecientes ? orden : InicioViewModel.OrdenPopular;

        // Solo se conservan los valores de la modalidad elegida; una modalidad incompleta no filtra.
        if (string.IsNullOrEmpty(fechaModo) && fecha.HasValue) fechaModo = InicioViewModel.FechaDia;
        if (desde.HasValue && hasta.HasValue && desde > hasta) (desde, hasta) = (hasta, desde);
        FiltroFecha? filtroFecha = fechaModo switch
        {
            InicioViewModel.FechaAnio when anio is >= 1 and <= 9999 => FiltroFecha.Anio(anio.Value),
            InicioViewModel.FechaMes when anio is >= 1 and <= 9999 && mes is >= 1 and <= 12 => FiltroFecha.Mes(anio.Value, mes.Value),
            InicioViewModel.FechaDia when fecha.HasValue => FiltroFecha.Dia(fecha.Value),
            InicioViewModel.FechaRango when desde.HasValue || hasta.HasValue => FiltroFecha.Rango(desde, hasta),
            _ => null,
        };
        if (filtroFecha is null) fechaModo = string.Empty;

        var videojuegos = await new VideojuegoService(unitOfWork).BuscarAsync(filtro, filtroFecha, categoria, orden switch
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
            FechaModo = fechaModo ?? string.Empty,
            Anio = fechaModo is InicioViewModel.FechaAnio or InicioViewModel.FechaMes ? anio : null,
            Mes = fechaModo == InicioViewModel.FechaMes ? mes : null,
            Fecha = fechaModo == InicioViewModel.FechaDia ? fecha : null,
            Desde = fechaModo == InicioViewModel.FechaRango ? desde : null,
            Hasta = fechaModo == InicioViewModel.FechaRango ? hasta : null,
            Categorias = WikiGamesPaginas.ArbolCategorias(categorias),
            // Con categorías: la tarjeta muestra el chip de categoría con forma de mando.
            Videojuegos = videojuegos.Select(VideojuegoAssembler.ToViewModelConCategorias).ToList(),
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
