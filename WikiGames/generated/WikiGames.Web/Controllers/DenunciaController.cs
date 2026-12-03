// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(DenunciaController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;

using WikiGames.Domain.Enums;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

/*PROTECTED REGION ID(DenunciaController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class DenunciaController : Controller
{
    /*PROTECTED REGION ID(DenunciaController_dependencies) START*/
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _useCaseUnitOfWorkFactory;
    private readonly DenunciaService _denunciaService;
    private readonly ILogger<DenunciaController> _logger;
    private readonly WikiGames.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public DenunciaController(DenunciaService denunciaService, WikiGames.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, WikiGames.Application.Abstractions.IUnitOfWorkFactory useCaseUnitOfWorkFactory, ILogger<DenunciaController>? logger = null)
    {
        _denunciaService = denunciaService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;
        _useCaseUnitOfWorkFactory = useCaseUnitOfWorkFactory;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<DenunciaController>.Instance;
    }
    /*PROTECTED REGION END*/
}
