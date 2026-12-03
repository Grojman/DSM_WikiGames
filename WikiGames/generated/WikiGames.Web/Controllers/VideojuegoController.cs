// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(VideojuegoController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;

using WikiGames.Domain.Enums;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

/*PROTECTED REGION ID(VideojuegoController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class VideojuegoController : Controller
{
    /*PROTECTED REGION ID(VideojuegoController_dependencies) START*/
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _useCaseUnitOfWorkFactory;
    private readonly VideojuegoService _videojuegoService;
    private readonly ContenidoService _contenidoService;
    private readonly ILogger<VideojuegoController> _logger;
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public VideojuegoController(VideojuegoService videojuegoService, ContenidoService contenidoService, WikiGames.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, WikiGames.Application.Abstractions.IUnitOfWorkFactory useCaseUnitOfWorkFactory, ILogger<VideojuegoController>? logger = null)
    {
        _videojuegoService = videojuegoService;
        _contenidoService = contenidoService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;
        _useCaseUnitOfWorkFactory = useCaseUnitOfWorkFactory;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<VideojuegoController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindByNombre_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByNombre(string p_texto)
    {
    /*PROTECTED REGION ID(VideojuegoController_FindByNombre_GET_body) START*/

        var result = await _videojuegoService.FindByNombreAsync(p_texto);
        return Ok(result.Select(VideojuegoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindByCategoria_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByCategoria(string p_texto)
    {
    /*PROTECTED REGION ID(VideojuegoController_FindByCategoria_GET_body) START*/

        var result = await _videojuegoService.FindByCategoriaAsync(p_texto);
        return Ok(result.Select(VideojuegoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindRecientes_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindRecientes()
    {
    /*PROTECTED REGION ID(VideojuegoController_FindRecientes_GET_body) START*/

        var result = await _videojuegoService.FindRecientesAsync();
        return Ok(result.Select(VideojuegoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindAntiguos_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindAntiguos()
    {
    /*PROTECTED REGION ID(VideojuegoController_FindAntiguos_GET_body) START*/

        var result = await _videojuegoService.FindAntiguosAsync();
        return Ok(result.Select(VideojuegoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindByMeGusta_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByMeGusta()
    {
    /*PROTECTED REGION ID(VideojuegoController_FindByMeGusta_GET_body) START*/

        var result = await _videojuegoService.FindByMeGustaAsync();
        return Ok(result.Select(VideojuegoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindPopulares_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindPopulares()
    {
    /*PROTECTED REGION ID(VideojuegoController_FindPopulares_GET_body) START*/

        var result = await _videojuegoService.FindPopularesAsync();
        return Ok(result.Select(VideojuegoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(VideojuegoController_AddUsuarioFavorito_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> AddUsuarioFavorito(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
    /*PROTECTED REGION ID(VideojuegoController_AddUsuarioFavorito_POST_body) START*/

        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _contenidoService.AddUsuarioFavoritoAsync(p_oid, p_usuario_oids);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(VideojuegoController_AddUsuarioMeGusta_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> AddUsuarioMeGusta(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
    /*PROTECTED REGION ID(VideojuegoController_AddUsuarioMeGusta_POST_body) START*/

        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _contenidoService.AddUsuarioMeGustaAsync(p_oid, p_usuario_oids);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(VideojuegoController_QuitarUsuarioMeGusta_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> QuitarUsuarioMeGusta(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
    /*PROTECTED REGION ID(VideojuegoController_QuitarUsuarioMeGusta_POST_body) START*/

        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _contenidoService.QuitarUsuarioMeGustaAsync(p_oid, p_usuario_oids);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindByTextoLinQ_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByTextoLinQ(string p_texto)
    {
    /*PROTECTED REGION ID(VideojuegoController_FindByTextoLinQ_GET_body) START*/

        var result = await _contenidoService.FindByTextoLinQAsync(p_texto);
        return Ok(result.Select(ContenidoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindOrderByFecha_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindOrderByFecha()
    {
    /*PROTECTED REGION ID(VideojuegoController_FindOrderByFecha_GET_body) START*/

        var result = await _contenidoService.FindOrderByFechaAsync();
        return Ok(result.Select(ContenidoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindOrderMeGusta_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindOrderMeGusta()
    {
    /*PROTECTED REGION ID(VideojuegoController_FindOrderMeGusta_GET_body) START*/

        var result = await _contenidoService.FindOrderMeGustaAsync();
        return Ok(result.Select(ContenidoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VideojuegoController_FindBYUserLiked_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindBYUserLiked(int p_user)
    {
    /*PROTECTED REGION ID(VideojuegoController_FindBYUserLiked_GET_body) START*/

        var result = await _contenidoService.FindBYUserLikedAsync(p_user);
        return Ok(result.Select(ContenidoAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }
}
