// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(AccionSistemaController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;

using WikiGames.Domain.Enums;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

/*PROTECTED REGION ID(AccionSistemaController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class AccionSistemaController : Controller
{
    /*PROTECTED REGION ID(AccionSistemaController_dependencies) START*/
    private readonly AccionSistemaService _accionSistemaService;
    private readonly ILogger<AccionSistemaController> _logger;
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public AccionSistemaController(AccionSistemaService accionSistemaService, WikiGames.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, ILogger<AccionSistemaController>? logger = null)
    {
        _accionSistemaService = accionSistemaService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;

        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<AccionSistemaController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(AccionSistemaController_FindByFechaLinQ_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByFechaLinQ(DateTime p_fecha)
    {
    /*PROTECTED REGION ID(AccionSistemaController_FindByFechaLinQ_GET_body) START*/

        var result = await _accionSistemaService.FindByFechaLinQAsync(p_fecha);
        return Ok(result.Select(AccionSistemaAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }
}
