using Microsoft.Extensions.Logging;
using NHibernate;
using NHibernate.Linq;
using WikiGames.Application.Abstractions;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;
using WikiGames.Domain.ValueObjects;
using WikiGames.Infrastructure.Exceptions;

namespace WikiGames.Infrastructure.Repositories;

public sealed class UsuarioRepository : RepositoryBase<Usuario>, IUsuarioRepository
{
    public UsuarioRepository(ILogger<UsuarioRepository>? logger = null)
        : base(logger)
    {
    }

    public UsuarioRepository(ISession session, ILogger<UsuarioRepository>? logger = null)
        : base(session, logger)
    {
    }

    public UsuarioRepository(ISessionFactory sessionFactory, ILogger<UsuarioRepository>? logger = null)
        : base(sessionFactory, logger)
    {
    }

    public async Task<IReadOnlyList<Usuario>> ReadAllAsync()
    {
        try
        {
            using var context = OpenSession();
            return await context.Session.Query<Usuario>().ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading all {Entity} entities.", EntityName);
            throw new DataException($"Error reading all {EntityName} entities.", ex);
        }
    }

    public async Task<Usuario?> ReadAsync(object id)
    {
        try
        {
            using var context = OpenSession();
            return await context.Session.GetAsync<Usuario>(id);
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error reading {Entity} entity with id {EntityId}.", EntityName, id);
            throw new DataException($"Error reading {EntityName} entity.", ex);
        }
    }

    public async Task SaveAsync(Usuario entity)
    {
        await ExecuteRepositoryOperationInTransactionAsync(
            "Save",
            session => session.SaveOrUpdateAsync(entity),
            $"Error saving {EntityName} entity.");
    }

    public async Task DeleteAsync(Usuario entity)
    {
        await ExecuteRepositoryOperationInTransactionAsync(
            "Delete",
            session => session.DeleteAsync(entity),
            $"Error deleting {EntityName} entity.");
    }

    public async Task<IReadOnlyList<Usuario>> FindByNameLinQAsync(string p_name)
    {
        try
        {
            using var context = OpenSession();
            return await context.Session.Query<Usuario>()
                .Where(entity => entity.Name.Contains(p_name))
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error executing ReadFilter Usuario.findByNameLinQ.");
            throw new DataException("Error executing ReadFilter Usuario.findByNameLinQ.", ex);
        }
    }

    public async Task<IReadOnlyList<Usuario>> FindByTipoUsuarioAsync(Rol p_rol)
    {
        try
        {
            using var context = OpenSession();
            return await context.Session.Query<Usuario>()
                .Where(entity => entity.RolUsuario == p_rol)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error executing ReadFilter Usuario.findByTipoUsuario.");
            throw new DataException("Error executing ReadFilter Usuario.findByTipoUsuario.", ex);
        }
    }

    public async Task<IReadOnlyList<Usuario>> FindSolicitudesAdministradorAsync()
    {
        try
        {
            using var context = OpenSession();
            return await context.Session.Query<Usuario>()
                .Where(entity => entity.SolicitaAdmin)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Error executing ReadFilter Usuario.findSolicitudesAdministrador.");
            throw new DataException("Error executing ReadFilter Usuario.findSolicitudesAdministrador.", ex);
        }
    }
}