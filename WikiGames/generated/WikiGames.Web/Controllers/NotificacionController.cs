// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(NotificacionController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;

using WikiGames.Domain.Enums;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

/*PROTECTED REGION ID(NotificacionController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class NotificacionController : Controller
{
    /*PROTECTED REGION ID(NotificacionController_dependencies) START*/
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _useCaseUnitOfWorkFactory;
    private readonly NotificacionService _notificacionService;
    private readonly ILogger<NotificacionController> _logger;
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public NotificacionController(NotificacionService notificacionService, WikiGames.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, WikiGames.Application.Abstractions.IUnitOfWorkFactory useCaseUnitOfWorkFactory, ILogger<NotificacionController>? logger = null)
    {
        _notificacionService = notificacionService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;
        _useCaseUnitOfWorkFactory = useCaseUnitOfWorkFactory;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<NotificacionController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(NotificacionController_FindByFecha_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> FindByFecha(DateTime p_fecha)
    {
    /*PROTECTED REGION ID(NotificacionController_FindByFecha_GET_body) START*/

        var result = await _notificacionService.FindByFechaAsync(p_fecha);
        return Ok(result.Select(NotificacionAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }
}
