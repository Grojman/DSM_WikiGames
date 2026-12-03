using WikiGames.Application.Abstractions;
using WikiGames.Application.Exceptions;
using WikiGames.Application.Services;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;

namespace WikiGames.Tests.Manual;

/// <summary>
/// Contrato de cada operación manual: se ejecuta contra una base de datos SQLite real y se comprueba,
/// desde una sesión nueva, lo que queda guardado. Los casos de error adicionales están en
/// UseCaseTransactionTests y CustomOperationTests.
/// </summary>
public sealed class ManualOperationTests
{
    [Fact]
    public async Task Videojuego_NewCustomized_Customized_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");

        Videojuego v = await s.VideojuegoUseCase.NewCustomizedAsync("Texto", "Titulo", "https://example.com/juego", "uploads/portada.png", autor.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Videojuego leido = (await uow.VideojuegoRepository.ReadAsync(v.Id))!;
        Assert.Equal("Texto", leido.Texto);
        Assert.Equal("Titulo", leido.Titulo);
        Assert.Equal("https://example.com/juego", leido.Enlace);
        Assert.Equal("uploads/portada.png", leido.Imagen);
        Assert.Equal(autor.Id, leido.UsuarioCreador.Id);
        Assert.Equal(EstadoContenido.Pendiente, leido.Estado);
        Assert.Equal(0f, leido.PuntuacionMedia);
        Assert.Equal(0, leido.NumeroMeGusta);
    }

    [Fact]
    public async Task Videojuego_AprobarVideojuego_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Videojuego aprobado = await s.CrearVideojuegoAsync(autor, "Aprobado");
        Videojuego otro = await s.CrearVideojuegoAsync(autor, "Otro");

        await s.VideojuegoUseCase.AprobarVideojuegoAsync(aprobado.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(EstadoContenido.Aprobado, (await uow.VideojuegoRepository.ReadAsync(aprobado.Id))!.Estado);
        Assert.Equal(EstadoContenido.Pendiente, (await uow.VideojuegoRepository.ReadAsync(otro.Id))!.Estado);
        var aviso = Assert.Single(await s.LeerNotificacionesAsync());
        Assert.Equal(new[] { autor.Id }, aviso.Notificados);
    }

    [Fact]
    public async Task Videojuego_RechazarVideojuego_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario moderador = await s.CrearUsuarioAsync("Mod", Rol.Moderador);
        Videojuego v = await s.CrearVideojuegoAsync(autor);

        await s.VideojuegoUseCase.RechazarVideojuegoAsync(v.Id, "Ficha incompleta", moderador.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(EstadoContenido.Rechazado, (await uow.VideojuegoRepository.ReadAsync(v.Id))!.Estado);
        Rechazo rechazo = Assert.Single(await uow.RechazoRepository.ReadAllAsync());
        Assert.Equal("Ficha incompleta", rechazo.Motivo);
        Assert.Equal(moderador.Id, rechazo.Gestor.Id);
        Assert.Equal(v.Id, rechazo.Videojuego.Id);
    }

    [Fact]
    public async Task Categoria_CrearSubcategoria_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Categoria padre = await new CategoriaService(s.UnitOfWork).NewAsync("Acción");

        Categoria hija = await s.CategoriaUseCase.CrearSubcategoriaAsync(padre.Id, "Shooter");

        await using IUnitOfWork uow = s.NuevaSesion();
        Categoria leida = (await uow.CategoriaRepository.ReadAsync(hija.Id))!;
        Assert.Equal("Shooter", leida.Name);
        Assert.Equal(padre.Id, leida.Padre!.Id);
        Assert.Equal(new[] { hija.Id }, (await uow.CategoriaRepository.ReadAsync(padre.Id))!.Hijos.Select(h => h.Id));
    }

    [Fact]
    public async Task Denuncia_NewCustomized_CustomizedTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario denunciante = await s.CrearUsuarioAsync("Denunciante");

        Denuncia d = await s.DenunciaUseCase.NewCustomizedAsync(denunciante.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Denuncia leida = (await uow.DenunciaRepository.ReadAsync(d.Id))!;
        Assert.Equal(EstadoContenido.Pendiente, leida.Estado);
        Assert.Equal(DateTime.Today, leida.Fecha.Date);
        Assert.Equal(denunciante.Id, leida.Denunciante.Id);
    }

    [Fact]
    public async Task Denuncia_AprobarDenuncia_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario denunciante = await s.CrearUsuarioAsync("Denunciante");
        Denuncia d = await s.CrearDenunciaAsync(denunciante, EstadoContenido.Pendiente);

        await s.DenunciaUseCase.AprobarDenunciaAsync(d.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(EstadoContenido.Aprobado, (await uow.DenunciaRepository.ReadAsync(d.Id))!.Estado);
        var aviso = Assert.Single(await s.LeerNotificacionesAsync());
        Assert.Equal(new[] { denunciante.Id }, aviso.Notificados);
    }

    [Fact]
    public async Task Denuncia_RechazarDenuncia_Custom_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario denunciante = await s.CrearUsuarioAsync("Denunciante");
        Denuncia rechazada = await s.CrearDenunciaAsync(denunciante, EstadoContenido.Pendiente);
        Denuncia otra = await s.CrearDenunciaAsync(denunciante, EstadoContenido.Pendiente);

        await new DenunciaService(s.UnitOfWork).RechazarDenunciaAsync(rechazada.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(EstadoContenido.Rechazado, (await uow.DenunciaRepository.ReadAsync(rechazada.Id))!.Estado);
        Assert.Equal(EstadoContenido.Pendiente, (await uow.DenunciaRepository.ReadAsync(otra.Id))!.Estado);
    }

    [Fact]
    public async Task Valoracion_ActualizarValoracion_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(autor);
        Valoracion cambiada = await s.ValoracionUseCase.NewAsync("a", 2f, autor.Id, v.Id);
        await s.ValoracionUseCase.NewAsync("b", 4f, autor.Id, v.Id);

        await s.ValoracionUseCase.ActualizarValoracionAsync(cambiada.Id, 10f);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(10f, (await uow.ValoracionRepository.ReadAsync(cambiada.Id))!.Puntuacion);
        Assert.Equal(7f, (await uow.VideojuegoRepository.ReadAsync(v.Id))!.PuntuacionMedia);
    }

    [Fact]
    public async Task Valoracion_New_CustomizedTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario critico = await s.CrearUsuarioAsync("Critico");
        Videojuego v = await s.CrearVideojuegoAsync(autor);

        Valoracion nueva = await s.ValoracionUseCase.NewAsync("Muy bueno", 8f, critico.Id, v.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Valoracion leida = (await uow.ValoracionRepository.ReadAsync(nueva.Id))!;
        Assert.Equal("Muy bueno", leida.Texto);
        Assert.Equal(8f, leida.Puntuacion);
        Assert.Equal(critico.Id, leida.UsuarioCreador.Id);
        Assert.Equal(v.Id, leida.Videojuego.Id);
        Assert.Equal(8f, (await uow.VideojuegoRepository.ReadAsync(v.Id))!.PuntuacionMedia);
    }

    [Fact]
    public async Task Valoracion_EliminarValoracion_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(autor);
        Valoracion borrada = await s.ValoracionUseCase.NewAsync("a", 2f, autor.Id, v.Id);
        Valoracion conservada = await s.ValoracionUseCase.NewAsync("b", 6f, autor.Id, v.Id);

        await s.ValoracionUseCase.EliminarValoracionAsync(borrada.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(new[] { conservada.Id }, (await uow.ValoracionRepository.ReadAllAsync()).Select(x => x.Id));
        Assert.Equal(6f, (await uow.VideojuegoRepository.ReadAsync(v.Id))!.PuntuacionMedia);
    }

    [Fact]
    public async Task Contenido_NewCustomized_Customized_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");

        Contenido c = await new ContenidoService(s.UnitOfWork).NewCustomizedAsync("Hola", autor.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Contenido leido = Assert.Single(await uow.ContenidoRepository.ReadAllAsync());
        Assert.Equal(c.Id, leido.Id);
        Assert.Equal("Hola", leido.Texto);
        Assert.Equal(0, leido.NumeroMeGusta);
        Assert.Equal(autor.Id, leido.UsuarioCreador.Id);
    }

    [Fact]
    public async Task Contenido_DarMeGusta_CustomTransaction_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario fan = await s.CrearUsuarioAsync("Fan");
        Videojuego v = await s.CrearVideojuegoAsync(autor);

        await s.ContenidoUseCase.DarMeGustaAsync(v.Id, fan.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Contenido leido = (await uow.ContenidoRepository.ReadAsync(v.Id))!;
        Assert.Equal(1, leido.NumeroMeGusta);
        Assert.Equal(new[] { fan.Id }, leido.UsuariosMeGusta.Select(u => u.Id));
    }

    [Fact]
    public async Task Contenido_RetirarMeGusta_Custom_Manual_Contract()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario fan = await s.CrearUsuarioAsync("Fan");
        Usuario otro = await s.CrearUsuarioAsync("Otro");
        Videojuego v = await s.CrearVideojuegoAsync(autor);
        await s.ContenidoUseCase.DarMeGustaAsync(v.Id, fan.Id);
        await s.ContenidoUseCase.DarMeGustaAsync(v.Id, otro.Id);

        await new ContenidoService(s.UnitOfWork).RetirarMeGustaAsync(v.Id, fan.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Contenido leido = (await uow.ContenidoRepository.ReadAsync(v.Id))!;
        Assert.Equal(1, leido.NumeroMeGusta);
        Assert.Equal(new[] { otro.Id }, leido.UsuariosMeGusta.Select(u => u.Id));
        await Assert.ThrowsAsync<ModelException>(() => new ContenidoService(s.UnitOfWork).RetirarMeGustaAsync(v.Id, fan.Id));
    }
}
