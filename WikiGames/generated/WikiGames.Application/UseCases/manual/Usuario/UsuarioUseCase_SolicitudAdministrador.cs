using WikiGames.Application.Abstractions;
using WikiGames.Application.Exceptions;
using WikiGames.Application.Services;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;

        /*PROTECTED REGION ID(usingWikiGames.Application.UseCases_Usuario_solicitudAdministrador) ENABLED START*/
        // references to other libraries
        /*PROTECTED REGION END*/

namespace WikiGames.Application.UseCases.Usuario;

/// <summary>
/// Solicitudes para ser administrador.
/// La cuenta siempre se crea como usuario normal (Registrado); la solicitud queda pendiente
/// (Usuario.solicitaAdmin) hasta que un administrador la acepta o la rechaza. Rechazarla NO
/// elimina la cuenta. En ambos casos el solicitante recibe una notificación.
/// </summary>
public sealed partial class UsuarioUseCase
{
    /// <summary>Marca la solicitud del usuario y avisa a todos los administradores.</summary>
    public async Task SolicitarAdministradorAsync(int p_oid)
    {
        /*PROTECTED REGION ID(WikiGames.Application.UseCases_Usuario_solicitarAdministrador) ENABLED START*/
        try
        {
            await _unitOfWork.BeginTransactionAsync("UsuarioUseCase.SolicitarAdministradorAsync");

            global::WikiGames.Domain.Entities.Usuario usuario = await _unitOfWork.UsuarioRepository.ReadAsync(p_oid)
                ?? throw new ModelException($"No existe el usuario {p_oid}.");

            if (usuario.RolUsuario == Rol.Administrador)
            {
                throw new ModelException("El usuario ya es administrador.");
            }

            if (usuario.SolicitaAdmin)
            {
                throw new ModelException("El usuario ya tiene una solicitud de administrador pendiente.");
            }

            usuario.SolicitaAdmin = true;
            await _unitOfWork.UsuarioRepository.SaveAsync(usuario);

            var administradores = (await _unitOfWork.UsuarioRepository.FindByTipoUsuarioAsync(Rol.Administrador))
                .Select(a => a.Id)
                .ToList();
            if (administradores.Count > 0)
            {
                await NuevaNotificacionAsync(
                    $"{usuario.Name} ha solicitado ser administrador. Puedes aceptar o rechazar la solicitud en la página de Usuarios.",
                    administradores);
            }

            await _unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync();
            throw new ModelException("Application error while executing use case Usuario.solicitarAdministrador.", ex);
        }
        /*PROTECTED REGION END*/
    }

    /// <summary>
    /// Un administrador acepta (el usuario pasa a Administrador) o rechaza (sigue con su rol actual)
    /// una solicitud pendiente. El solicitante recibe una notificación con el resultado.
    /// </summary>
    public async Task ResolverSolicitudAdministradorAsync(int p_oid, int p_admin_oid, bool p_aceptar)
    {
        /*PROTECTED REGION ID(WikiGames.Application.UseCases_Usuario_resolverSolicitudAdministrador) ENABLED START*/
        try
        {
            await _unitOfWork.BeginTransactionAsync("UsuarioUseCase.ResolverSolicitudAdministradorAsync");

            global::WikiGames.Domain.Entities.Usuario admin = await _unitOfWork.UsuarioRepository.ReadAsync(p_admin_oid)
                ?? throw new ModelException($"No existe el usuario {p_admin_oid}.");
            if (admin.RolUsuario != Rol.Administrador)
            {
                throw new ModelException("Solo un administrador puede resolver solicitudes de administrador.");
            }

            global::WikiGames.Domain.Entities.Usuario usuario = await _unitOfWork.UsuarioRepository.ReadAsync(p_oid)
                ?? throw new ModelException($"No existe el usuario {p_oid}.");
            if (!usuario.SolicitaAdmin)
            {
                throw new ModelException($"{usuario.Name} no tiene ninguna solicitud de administrador pendiente.");
            }

            usuario.SolicitaAdmin = false;
            if (p_aceptar)
            {
                usuario.RolUsuario = Rol.Administrador;
            }
            await _unitOfWork.UsuarioRepository.SaveAsync(usuario);

            await NuevaNotificacionAsync(
                p_aceptar
                    ? $"¡Tu solicitud para ser administrador ha sido aceptada por {admin.Name}! Cierra sesión y vuelve a entrar para empezar a usar tus nuevos permisos."
                    : $"Tu solicitud para ser administrador ha sido rechazada por {admin.Name}. Tu cuenta sigue activa con los mismos permisos que tenía.",
                new[] { usuario.Id });

            await _unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync();
            throw new ModelException("Application error while executing use case Usuario.resolverSolicitudAdministrador.", ex);
        }
        /*PROTECTED REGION END*/
    }

    private Task NuevaNotificacionAsync(string texto, IReadOnlyList<int> destinatarios)
    {
        var notificacionUseCase = _utils is null
            ? new global::WikiGames.Application.UseCases.Notificacion.NotificacionUseCase(_unitOfWork)
            : new global::WikiGames.Application.UseCases.Notificacion.NotificacionUseCase(_unitOfWork, _utils);
        return notificacionUseCase.NewAsync(texto, DateTime.Now, destinatarios);
    }
}
