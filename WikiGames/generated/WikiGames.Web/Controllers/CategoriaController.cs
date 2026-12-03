// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(CategoriaController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;

using WikiGames.Domain.Enums;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

/*PROTECTED REGION ID(CategoriaController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class CategoriaController : Controller
{
    /*PROTECTED REGION ID(CategoriaController_dependencies) START*/
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _useCaseUnitOfWorkFactory;
    private readonly CategoriaService _categoriaService;
    private readonly ILogger<CategoriaController> _logger;
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public CategoriaController(CategoriaService categoriaService, WikiGames.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, WikiGames.Application.Abstractions.IUnitOfWorkFactory useCaseUnitOfWorkFactory, ILogger<CategoriaController>? logger = null)
    {
        _categoriaService = categoriaService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;
        _useCaseUnitOfWorkFactory = useCaseUnitOfWorkFactory;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<CategoriaController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(CategoriaController_AddHijo_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> AddHijo(int p_oid, IReadOnlyList<int> p_categoria2_oids)
    {
    /*PROTECTED REGION ID(CategoriaController_AddHijo_POST_body) START*/

        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _categoriaService.AddHijoAsync(p_oid, p_categoria2_oids);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(CategoriaController_AddPadre_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> AddPadre(int p_oid, int p_categoria2_oid)
    {
    /*PROTECTED REGION ID(CategoriaController_AddPadre_POST_body) START*/

        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _categoriaService.AddPadreAsync(p_oid, p_categoria2_oid);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(CategoriaController_FindByNameLinQ_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByNameLinQ(string p_name)
    {
    /*PROTECTED REGION ID(CategoriaController_FindByNameLinQ_GET_body) START*/

        var result = await _categoriaService.FindByNameLinQAsync(p_name);
        return Ok(result.Select(CategoriaAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }
}
