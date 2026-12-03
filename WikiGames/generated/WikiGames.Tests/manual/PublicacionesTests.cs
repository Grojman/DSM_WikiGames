using WikiGames.Application.Abstractions;
using WikiGames.Application.Exceptions;
using WikiGames.Application.Services;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;

namespace WikiGames.Tests.Manual;

/// <summary>El autor edita sus comentarios y valoraciones; solo los administradores eliminan contenido.</summary>
public sealed class PublicacionesTests
{
    private static Task EliminarEnSesionNuevaAsync(WikiGamesScenario s, int id, Usuario usuario) => EjecutarAsync(s, uow =>
        new Application.UseCases.Contenido.ContenidoUseCase(uow, s.Utils).EliminarPublicacionAsync(id, usuario.Id));

    private static async Task EjecutarAsync(WikiGamesScenario s, Func<IUnitOfWork, Task> accion)
    {
        await using IUnitOfWork uow = s.NuevaSesion();
        await accion(uow);
    }

    [Fact]
    public async Task EditarComentario_SoloElAutorYConTexto()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Comentario c = await s.CrearComentarioAsync(await s.CrearTemaAsync(await s.CrearVideojuegoAsync(autor), autor), autor, "Original");
        var service = new ComentarioService(s.UnitOfWork);

        await Assert.ThrowsAsync<ModelException>(() => service.EditarTextoAsync(c.Id, admin.Id, "Ajeno"));
        await Assert.ThrowsAsync<ModelException>(() => service.EditarTextoAsync(c.Id, autor.Id, "  "));
        await EjecutarAsync(s, async uow => Assert.Equal("Original", (await uow.ComentarioRepository.ReadAsync(c.Id))!.Texto));

        await service.EditarTextoAsync(c.Id, autor.Id, " Editado ");
        await EjecutarAsync(s, async uow => Assert.Equal("Editado", (await uow.ComentarioRepository.ReadAsync(c.Id))!.Texto));
    }

    [Fact]
    public async Task EditarValoracion_DelAutor_CambiaTextoPuntuacionYMedia()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(autor);
        Valoracion editada = await s.ValoracionUseCase.NewAsync("a", 2f, autor.Id, v.Id);
        await s.ValoracionUseCase.NewAsync("b", 4f, autor.Id, v.Id);

        await s.ValoracionUseCase.EditarValoracionAsync(editada.Id, autor.Id, "Mejor", 8f);

        await using IUnitOfWork uow = s.NuevaSesion();
        Valoracion leida = (await uow.ValoracionRepository.ReadAsync(editada.Id))!;
        Assert.Equal("Mejor", leida.Texto);
        Assert.Equal(8f, leida.Puntuacion);
        Assert.Equal(6f, leida.Videojuego.PuntuacionMedia);
    }

    [Theory]
    [InlineData(false, "Texto", 5f)]
    [InlineData(true, " ", 5f)]
    [InlineData(true, "Texto", 11f)]
    public async Task EditarValoracion_AjenaOInvalida_LanzaExcepcionYNoCambia(bool esAutor, string texto, float puntuacion)
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Valoracion val = await s.ValoracionUseCase.NewAsync("Original", 2f, autor.Id, (await s.CrearVideojuegoAsync(autor)).Id);

        await Assert.ThrowsAsync<ModelException>(() =>
            s.ValoracionUseCase.EditarValoracionAsync(val.Id, (esAutor ? autor : admin).Id, texto, puntuacion));

        await using IUnitOfWork uow = s.NuevaSesion();
        Valoracion leida = (await uow.ValoracionRepository.ReadAsync(val.Id))!;
        Assert.Equal("Original", leida.Texto);
        Assert.Equal(2f, leida.Puntuacion);
    }

    [Fact]
    public async Task EliminarPublicacion_Valoracion_LimpiaRelacionesRecalculaMediaYAvisa()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Videojuego v = await s.CrearVideojuegoAsync(admin);
        Valoracion borrada = await s.ValoracionUseCase.NewAsync("Mala", 2f, autor.Id, v.Id);
        await s.ValoracionUseCase.NewAsync("Buena", 8f, autor.Id, v.Id);
        await s.ContenidoUseCase.DarMeGustaAsync(borrada.Id, admin.Id);
        await s.ContenidoUseCase.AlternarFavoritoAsync(borrada.Id, admin.Id);
        Denuncia d = await s.CrearDenunciaAsync(admin, EstadoContenido.Pendiente);
        await new DenunciaService(s.UnitOfWork).AddContenidoDenunciadoAsync(d.Id, borrada.Id);

        await EliminarEnSesionNuevaAsync(s, borrada.Id, admin);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal("Buena", Assert.Single(await uow.ValoracionRepository.ReadAllAsync()).Texto);
        Assert.Equal(8f, (await uow.VideojuegoRepository.ReadAsync(v.Id))!.PuntuacionMedia);
        Assert.Single(await uow.DenunciaRepository.ReadAllAsync());
        Assert.Contains(await s.LeerNotificacionesAsync(), n => n.Texto.Contains("eliminado") && n.Notificados.SequenceEqual(new[] { autor.Id }));
    }

    [Fact]
    public async Task EliminarPublicacion_Comentario_ConservaLasRespuestasBajoSuPadre()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        TemaConversacion tema = await s.CrearTemaAsync(await s.CrearVideojuegoAsync(autor), autor);
        Comentario raiz = await s.CrearComentarioAsync(tema, autor, "Raíz");
        Comentario medio = await s.CrearComentarioAsync(tema, autor, "Medio");
        Comentario hoja = await s.CrearComentarioAsync(tema, autor, "Hoja");
        await s.ComentarioUseCase.AddRespuestaTransactionAsync(raiz.Id, new[] { medio.Id });
        await s.ComentarioUseCase.AddRespuestaTransactionAsync(medio.Id, new[] { hoja.Id });

        await EliminarEnSesionNuevaAsync(s, medio.Id, admin);
        await EjecutarAsync(s, async uow =>
        {
            Assert.Equal(2, (await uow.ComentarioRepository.ReadAllAsync()).Count);
            Assert.Equal(raiz.Id, (await uow.ComentarioRepository.ReadAsync(hoja.Id))!.ComentarioAsociado!.Id);
        });

        await EliminarEnSesionNuevaAsync(s, raiz.Id, admin);
        await EjecutarAsync(s, async uow => Assert.Null(Assert.Single(await uow.ComentarioRepository.ReadAllAsync()).ComentarioAsociado));
    }

    [Fact]
    public async Task EliminarPublicacion_Tema_BorraSusComentariosYConservaElVideojuego()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Videojuego v = await s.CrearVideojuegoAsync(admin);
        TemaConversacion tema = await s.CrearTemaAsync(v, admin);
        TemaConversacion otro = await s.CrearTemaAsync(v, admin);
        Comentario raiz = await s.CrearComentarioAsync(tema, admin);
        Comentario respuesta = await s.CrearComentarioAsync(tema, admin);
        await s.ComentarioUseCase.AddRespuestaTransactionAsync(raiz.Id, new[] { respuesta.Id });

        await EliminarEnSesionNuevaAsync(s, tema.Id, admin);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(new[] { v.Id, otro.Id }.Order(), (await uow.ContenidoRepository.ReadAllAsync()).Select(c => c.Id).Order());
    }

    [Fact]
    public async Task EliminarPublicacion_AutorOModerador_LanzaExcepcionYNoBorra()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario moderador = await s.CrearUsuarioAsync("Mod", Rol.Moderador);
        Comentario c = await s.CrearComentarioAsync(await s.CrearTemaAsync(await s.CrearVideojuegoAsync(autor), autor), autor);

        await Assert.ThrowsAsync<ModelException>(() => EliminarEnSesionNuevaAsync(s, c.Id, autor));
        await Assert.ThrowsAsync<ModelException>(() => EliminarEnSesionNuevaAsync(s, c.Id, moderador));

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.NotNull(await uow.ComentarioRepository.ReadAsync(c.Id));
    }
}
