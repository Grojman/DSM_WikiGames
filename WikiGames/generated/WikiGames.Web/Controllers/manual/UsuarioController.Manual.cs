// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(UsuarioController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WikiGames.Domain.Entities;
using WikiGames.Application.Services;
using WikiGames.Web.Assemblers;
using WikiGames.Web.Utils.Security;

using WikiGames.Domain.Enums;
using WikiGames.Web.Models.Usuarios;
using WikiGames.Application.Exceptions;
using WikiGames.Web.Utils.Paginas;
using WikiGames.Web.ViewModels.Paginas;
/*PROTECTED REGION END*/

namespace WikiGames.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(UsuarioController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION END*/
public partial class UsuarioController
{
    // =====================================================================
    // Página WikiGames "Usuarios" (admin-usuarios.html). Solo administradores.
    // Acciones enteramente manuales: HARIA las conserva al regenerar.
    // =====================================================================

    [HttpGet]
    [Authorize(Roles = UserRoles.Administrador)]
    public async Task<IActionResult> Lista(string? q)
    {
        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var usuarios = await unitOfWork.UsuarioRepository.ReadAllAsync();
        var juegosPorUsuario = (await unitOfWork.VideojuegoRepository.ReadAllAsync())
            .Where(v => v.UsuarioCreador is not null)
            .GroupBy(v => v.UsuarioCreador.Id)
            .ToDictionary(g => g.Key, g => g.Count());
        // Usuario.denunciasRecibidas (Denuncia.denunciado)
        var denunciasPorUsuario = (await unitOfWork.DenunciaRepository.ReadAllAsync())
            .Where(d => d.Denunciado is not null)
            .GroupBy(d => d.Denunciado!.Id)
            .ToDictionary(g => g.Key, g => g.Count());

        var filtro = q?.Trim();
        var es = StringComparer.Create(new System.Globalization.CultureInfo("es-ES"), true);
        WikiGames.Web.ViewModels.UsuarioViewModel ToVm(Usuario u)
        {
            var vm = UsuarioAssembler.ToViewModel(u);
            vm.NumeroVideojuegos = juegosPorUsuario.GetValueOrDefault(u.Id);
            vm.NumeroDenunciasRecibidas = denunciasPorUsuario.GetValueOrDefault(u.Id);
            vm.SolicitaAdmin = u.SolicitaAdmin;
            return vm;
        }
        var model = new ListaUsuariosViewModel
        {
            Q = filtro,
            AdministradorActualId = WikiGamesPaginas.UsuarioActualId(User) ?? 0,
            Usuarios = usuarios
                .Where(u => string.IsNullOrEmpty(filtro) || u.Name.Contains(filtro, StringComparison.CurrentCultureIgnoreCase))
                .OrderBy(u => u.Name, es)
                .Select(ToVm)
                .ToList(),
            // ReadFilter Usuario.findSolicitudesAdministrador
            Solicitudes = (await new UsuarioService(unitOfWork).FindSolicitudesAdministradorAsync())
                .OrderBy(u => u.Name, es)
                .Select(ToVm)
                .ToList(),
        };
        return View(model);
    }

    /// <summary>Cambia el rol entre Registrado y Moderador (UsuarioUseCase.actualizarRol).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Administrador)]
    public async Task<IActionResult> CambiarRol(int id, Rol rol, string? q)
    {
        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadAsync(id);
        if (entity is null) return NotFound();
        var nombre = entity.Name;

        try
        {
            // Las reglas (no se modifica a un administrador; solo Registrado <-> Moderador) están en el caso de uso.
            var useCase = new global::WikiGames.Application.UseCases.Usuario.UsuarioUseCase(unitOfWork, HttpContext.UnitOfWorkUtils());
            await useCase.ActualizarRolAsync(id, rol);
        }
        catch (ModelException error)
        {
            _logger.LogWarning(error, "Could not change the role of Usuario {Id}.", id);
            TempData["Toast"] = error.InnerException is ModelException regla ? regla.Message : $"No se ha podido cambiar el rol de {nombre}";
            return RedirectToAction(nameof(Lista), new { q });
        }

        TempData["Toast"] = $"{nombre} ahora es {(rol == Rol.Moderador ? "moderador" : "usuario normal")}";
        return RedirectToAction(nameof(Lista), new { q });
    }

    /// <summary>
    /// Acepta (el usuario pasa a Administrador) o rechaza (conserva su cuenta y su rol) una solicitud
    /// para ser administrador (UsuarioUseCase.resolverSolicitudAdministrador). El solicitante recibe una notificación.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Administrador)]
    public async Task<IActionResult> ResolverSolicitudAdmin(int id, bool aceptar, string? q)
    {
        var adminId = WikiGamesPaginas.UsuarioActualId(User);
        if (adminId is null) return Challenge();

        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadAsync(id);
        if (entity is null) return NotFound();
        var nombre = entity.Name;

        try
        {
            var useCase = new global::WikiGames.Application.UseCases.Usuario.UsuarioUseCase(unitOfWork, HttpContext.UnitOfWorkUtils());
            await useCase.ResolverSolicitudAdministradorAsync(id, adminId.Value, aceptar);
        }
        catch (ModelException error)
        {
            _logger.LogWarning(error, "Could not resolve the admin request of Usuario {Id}.", id);
            TempData["Toast"] = error.InnerException is ModelException regla ? regla.Message : $"No se ha podido resolver la solicitud de {nombre}";
            return RedirectToAction(nameof(Lista), new { q });
        }

        TempData["Toast"] = aceptar ? $"{nombre} ahora es administrador" : $"Solicitud de {nombre} rechazada";
        return RedirectToAction(nameof(Lista), new { q });
    }

    /// <summary>Elimina un usuario (UsuarioUseCase.destroy). Los administradores no se pueden eliminar aquí.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Administrador)]
    public async Task<IActionResult> Eliminar(int id, string? q)
    {
        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadAsync(id);
        if (entity is null) return NotFound();
        var nombre = entity.Name;
        if (entity.RolUsuario == Rol.Administrador || entity.Id == WikiGamesPaginas.UsuarioActualId(User))
        {
            TempData["Toast"] = "No se puede eliminar a un administrador";
            return RedirectToAction(nameof(Lista), new { q });
        }

        try
        {
            var useCase = new global::WikiGames.Application.UseCases.Usuario.UsuarioUseCase(unitOfWork, HttpContext.UnitOfWorkUtils());
            await useCase.DestroyAsync(id);
        }
        catch (ModelException error)
        {
            _logger.LogError(error, "Could not delete Usuario {Id}.", id);
            TempData["Toast"] = $"No se ha podido eliminar a «{nombre}»";
            return RedirectToAction(nameof(Lista), new { q });
        }

        TempData["Toast"] = $"Usuario «{nombre}» eliminado";
        return RedirectToAction(nameof(Lista), new { q });
    }

    // =====================================================================
    // Página WikiGames "Ajustes". Usuario autenticado: cambia su propia contraseña.
    // Acciones enteramente manuales: HARIA las conserva al regenerar.
    // =====================================================================

    [HttpGet]
    public IActionResult Ajustes()
    {
        if (WikiGamesPaginas.UsuarioActualId(User) is null) return Challenge();
        return View(new AjustesViewModel());
    }

    /// <summary>Cambia la contraseña del usuario actual (Usuario.modify) tras verificar la actual.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ajustes(AjustesViewModel model)
    {
        var usuarioId = WikiGamesPaginas.UsuarioActualId(User);
        if (usuarioId is null) return Challenge();

        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadAsync(usuarioId.Value);
        if (entity is null) return Challenge();

        if (ModelState.IsValid && !unitOfWork.PasswordHasher.VerifyPassword(entity.Password, model.PasswordActual))
            ModelState.AddModelError(nameof(model.PasswordActual), "La contraseña actual no es correcta.");
        if (ModelState.IsValid && unitOfWork.PasswordHasher.VerifyPassword(entity.Password, model.PasswordNueva))
            ModelState.AddModelError(nameof(model.PasswordNueva), "La nueva contraseña debe ser distinta de la actual.");
        if (!ModelState.IsValid) return View(model); // los <input type="password"> nunca reenvían su valor

        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Usuario.Ajustes");
            // Se hashea aquí para que un texto con forma de hash nunca se guarde tal cual.
            await new UsuarioService(unitOfWork).ModifyAsync(entity.Id, entity.Name, entity.Email,
                unitOfWork.PasswordHasher.HashPassword(model.PasswordNueva), entity.RolUsuario);
            await unitOfWork.CommitAsync();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            await unitOfWork.RollbackAsync();
            _logger.LogError(error, "Could not change the password of Usuario {Id}.", entity.Id);
            ModelState.AddModelError(string.Empty, "No se ha podido cambiar la contraseña. Inténtalo de nuevo.");
            return View(model); // los <input type="password"> nunca reenvían su valor
        }

        TempData["Toast"] = "Contraseña actualizada";
        return RedirectToAction(nameof(Ajustes));
    }

    // =====================================================================
    // Página WikiGames "Mi perfil". Usuario autenticado: datos propios y sus videojuegos.
    // Acciones enteramente manuales: HARIA las conserva al regenerar.
    // =====================================================================

    [HttpGet]
    public async Task<IActionResult> Perfil(EstadoContenido? estado)
    {
        var usuarioId = WikiGamesPaginas.UsuarioActualId(User);
        if (usuarioId is null) return Challenge();

        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadAsync(usuarioId.Value);
        if (entity is null) return Challenge();

        var videojuegos = (await unitOfWork.VideojuegoRepository.ReadAllAsync())
            .Where(v => v.UsuarioCreador?.Id == usuarioId.Value
                && (estado is null || v.Estado == estado))
            .OrderByDescending(v => v.FechaCreacion)
            .ThenByDescending(v => v.Id)
            .Select(VideojuegoAssembler.ToViewModelConCategorias)
            .ToList();

        return View(new PerfilUsuarioViewModel
        {
            Usuario = UsuarioAssembler.ToViewModel(entity),
            Estado = estado,
            Videojuegos = videojuegos,
        });
    }

    /// <summary>Actualiza el nombre y/o correo del usuario actual (Usuario.modify) y renueva la cookie de sesión.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarPerfil(string? name, string? email)
    {
        var usuarioId = WikiGamesPaginas.UsuarioActualId(User);
        if (usuarioId is null) return Challenge();

        var nuevoNombre = name?.Trim() ?? string.Empty;
        var nuevoEmail = email?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(nuevoNombre) || nuevoNombre.Length > 80)
        {
            TempData["Toast"] = "Indica un nombre de usuario válido (máximo 80 caracteres)";
            return RedirectToAction(nameof(Perfil));
        }

        if (string.IsNullOrWhiteSpace(nuevoEmail) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(nuevoEmail))
        {
            TempData["Toast"] = "Indica un correo electrónico válido";
            return RedirectToAction(nameof(Perfil));
        }

        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var entity = await unitOfWork.UsuarioRepository.ReadAsync(usuarioId.Value);
        if (entity is null) return Challenge();

        if (string.Equals(entity.Name, nuevoNombre, StringComparison.Ordinal)
            && string.Equals(entity.Email, nuevoEmail, StringComparison.Ordinal))
        {
            TempData["Toast"] = "No hay cambios que guardar";
            return RedirectToAction(nameof(Perfil));
        }

        var otros = (await unitOfWork.UsuarioRepository.ReadAllAsync())
            .Where(u => u.Id != usuarioId.Value)
            .ToList();
        if (otros.Any(u => string.Equals(u.Name, nuevoNombre, StringComparison.OrdinalIgnoreCase)))
        {
            TempData["Toast"] = $"El nombre «{nuevoNombre}» ya está en uso";
            return RedirectToAction(nameof(Perfil));
        }
        if (otros.Any(u => string.Equals(u.Email, nuevoEmail, StringComparison.OrdinalIgnoreCase)))
        {
            TempData["Toast"] = $"El correo «{nuevoEmail}» ya está en uso";
            return RedirectToAction(nameof(Perfil));
        }

        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Usuario.EditarPerfil");
            await new UsuarioService(unitOfWork).ModifyAsync(entity.Id, nuevoNombre, nuevoEmail, entity.Password, entity.RolUsuario);
            await unitOfWork.CommitAsync();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            await unitOfWork.RollbackAsync();
            _logger.LogError(error, "Could not update profile for Usuario {Id}.", entity.Id);
            TempData["Toast"] = "No se han podido guardar los cambios";
            return RedirectToAction(nameof(Perfil));
        }

        entity.Name = nuevoNombre;
        entity.Email = nuevoEmail;
        await HariaWebAuthentication.SignInAsync(HttpContext, "Usuario", entity.Id, entity);
        HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(entity));

        TempData["Toast"] = "Perfil actualizado";
        return RedirectToAction(nameof(Perfil));
    }

    /// <summary>Elimina un videojuego propio desde Mi perfil, limpiando sus relaciones y contenido hijo.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarVideojuego(int id, EstadoContenido? estado,
        [FromServices] WikiGames.Web.Utils.Files.IWebFileStorage files)
    {
        var usuarioId = WikiGamesPaginas.UsuarioActualId(User);
        if (usuarioId is null) return Challenge();

        await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
        var videojuego = await unitOfWork.VideojuegoRepository.ReadAsync(id);
        if (videojuego is null) return NotFound();
        if (videojuego.UsuarioCreador?.Id != usuarioId.Value) return Forbid();

        var titulo = videojuego.Titulo;
        var imagen = videojuego.Imagen;

        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Usuario.EliminarVideojuego");

            var contenidoService = new ContenidoService(unitOfWork);
            await contenidoService.LimpiarRelacionesAsync(videojuego);
            videojuego.Categorias.Clear();

            foreach (var valoracion in videojuego.Valoraciones.ToList())
                await contenidoService.LimpiarRelacionesAsync(valoracion);

            foreach (var tema in videojuego.Temas.ToList())
                await contenidoService.BorrarTemaConComentariosAsync(tema);
            videojuego.Temas.Clear();

            var rechazo = videojuego.Rechazo;
            videojuego.Rechazo = null;
            await unitOfWork.VideojuegoRepository.SaveAsync(videojuego);
            if (rechazo is not null)
                await unitOfWork.RechazoRepository.DeleteAsync(rechazo);

            await new VideojuegoService(unitOfWork).DestroyAsync(id);
            await unitOfWork.CommitAsync();
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            await unitOfWork.RollbackAsync();
            _logger.LogError(error, "Could not delete own Videojuego {Id} for Usuario {UsuarioId}.", id, usuarioId.Value);
            TempData["Toast"] = $"No se ha podido eliminar «{titulo}»";
            return RedirectToAction(nameof(Perfil), new { estado });
        }

        await files.DeleteEntityFileAsync(WikiGamesPaginas.ImagenGestionada(imagen));

        TempData["Toast"] = $"Videojuego «{titulo}» eliminado";
        return RedirectToAction(nameof(Perfil), new { estado });
    }
}
