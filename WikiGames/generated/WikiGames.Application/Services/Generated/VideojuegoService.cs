using WikiGames.Application.Abstractions;
using WikiGames.Application.Exceptions;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;

namespace WikiGames.Application.Services;

public sealed partial class VideojuegoService : ServiceEntity<Videojuego>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IVideojuegoRepository _repository;

    public VideojuegoService(IUnitOfWork unitOfWork)
        : this(unitOfWork, ownsUnitOfWork: false)
    {
    }

    public VideojuegoService(IUnitOfWorkFactory unitOfWorkFactory)
        : this(unitOfWorkFactory.Create(), ownsUnitOfWork: true)
    {
    }

    private VideojuegoService(IUnitOfWork unitOfWork, bool ownsUnitOfWork) : base(unitOfWork, unitOfWork.VideojuegoRepository, ownsUnitOfWork)
    {
        _unitOfWork = unitOfWork;
        _repository = unitOfWork.VideojuegoRepository;
    }

    public Task<Videojuego> AddVideojuegoDefaultAsync(Videojuego entity) =>
        AddDefaultAsync(entity);

    public Task DeleteVideojuegoDefaultAsync(int id) =>
        DeleteDefaultAsync(id);

    public Task<Videojuego?> ReadOIDVideojuegoDefaultAsync(int id) =>
        ReadOIDDefaultAsync(id);

    public Task<IReadOnlyList<Videojuego>> ReadAllVideojuegoDefaultAsync() =>
        ReadAllDefaultAsync();

    public Task<Videojuego> ModifierVideojuegoDefaultAsync(Videojuego entity) =>
        ModifierDefaultAsync(entity);

    public async Task DestroyAsync(int p_oid)
    {
        Videojuego entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Videojuego not found.");
        await _repository.DeleteAsync(entity);
    }

    public async Task ModifyAsync(int p_oid, string p_texto, DateTime p_fechaCreacion, int p_numeroMeGusta, string p_titulo, string p_enlace, string p_imagen, EstadoContenido p_estado, float p_puntuacionMedia, int p_usuarioCreador_oid)
    {
        Videojuego entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Videojuego not found.");
        entity.Texto = p_texto;
        entity.FechaCreacion = p_fechaCreacion;
        entity.NumeroMeGusta = p_numeroMeGusta;
        entity.Titulo = p_titulo;
        entity.Enlace = p_enlace;
        entity.Imagen = p_imagen;
        entity.Estado = p_estado;
        entity.PuntuacionMedia = p_puntuacionMedia;
        await _repository.SaveAsync(entity);
    }

    public async Task<Videojuego?> ReadOIDAsync(int p_oid)
    {
        return await _repository.ReadAsync(p_oid);
    }

    public async Task<IReadOnlyList<Videojuego>> ReadAllAsync()
    {
        return await _repository.ReadAllAsync();
    }

    public async Task<IReadOnlyList<Videojuego>> FindByNombreAsync(string p_texto)
    {
        return await _repository.FindByNombreAsync(p_texto);
    }

    public async Task<IReadOnlyList<Videojuego>> FindByCategoriaAsync(string p_texto)
    {
        return await _repository.FindByCategoriaAsync(p_texto);
    }

    public async Task<IReadOnlyList<Videojuego>> FindRecientesAsync()
    {
        return await _repository.FindRecientesAsync();
    }

    public async Task<IReadOnlyList<Videojuego>> FindByFechaEntreAsync(DateTime p_desde, DateTime p_hasta)
    {
        return await _repository.FindByFechaEntreAsync(p_desde, p_hasta);
    }

    public async Task<IReadOnlyList<Videojuego>> FindAntiguosAsync()
    {
        return await _repository.FindAntiguosAsync();
    }

    public async Task<IReadOnlyList<Videojuego>> FindByMeGustaAsync()
    {
        return await _repository.FindByMeGustaAsync();
    }

    public async Task<IReadOnlyList<Videojuego>> FindPopularesAsync()
    {
        return await _repository.FindPopularesAsync();
    }

}
