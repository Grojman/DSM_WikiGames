// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(RechazoController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;

using WikiGames.Domain.Enums;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

/*PROTECTED REGION ID(RechazoController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class RechazoController : Controller
{
    /*PROTECTED REGION ID(RechazoController_dependencies) START*/
    private readonly RechazoService _rechazoService;
    private readonly ILogger<RechazoController> _logger;
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public RechazoController(RechazoService rechazoService, WikiGames.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, ILogger<RechazoController>? logger = null)
    {
        _rechazoService = rechazoService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;

        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<RechazoController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(RechazoController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
    /*PROTECTED REGION ID(RechazoController_Details_GET_body) START*/

        var entity = await _rechazoService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        return View(RechazoAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }
}
