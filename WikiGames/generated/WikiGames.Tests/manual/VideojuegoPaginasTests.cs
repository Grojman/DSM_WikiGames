using WikiGames.Application.Abstractions;
using WikiGames.Application.Exceptions;
using WikiGames.Application.Services;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;

namespace WikiGames.Tests.Manual;

/// <summary>Lógica que antes estaba en los controladores: búsqueda de Inicio, favoritos y borrado de ficha.</summary>
public sealed class VideojuegoPaginasTests
{
    // ======================= Búsqueda de Inicio =======================

    [Fact]
    public async Task Buscar_SoloAprobadosYSinDistinguirMayusculas()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego aprobado = await s.CrearVideojuegoAsync(u, "Neon Rush", EstadoContenido.Aprobado);
        await s.CrearVideojuegoAsync(u, "Neon Pendiente");
        await s.CrearVideojuegoAsync(u, "Neon Rechazado", EstadoContenido.Rechazado);
        Videojuego otro = await s.CrearVideojuegoAsync(u, "Pixel", EstadoContenido.Aprobado);
        var service = new VideojuegoService(s.UnitOfWork);

        Assert.Equal(new[] { aprobado.Id }, (await service.BuscarAsync(" neon ", null, OrdenVideojuegos.Popular)).Select(v => v.Id));
        Assert.Equal(new[] { aprobado.Id, otro.Id }, (await service.BuscarAsync(null, null, OrdenVideojuegos.Popular)).Select(v => v.Id).Order());
    }

    [Fact]
    public async Task Buscar_PorCategoriaIncluyeSubcategoriasEIgnoraLaInexistente()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Categoria accion = await new CategoriaService(s.UnitOfWork).NewAsync("Acción");
        Categoria shooter = await s.CategoriaUseCase.CrearSubcategoriaAsync(accion.Id, "Shooter");
        Categoria tactico = await s.CategoriaUseCase.CrearSubcategoriaAsync(shooter.Id, "Táctico");
        Videojuego nieto = await s.CrearVideojuegoAsync(u, "Nieto", EstadoContenido.Aprobado);
        nieto.Categorias.Add(tactico);
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(nieto);
        Videojuego padre = await s.CrearVideojuegoAsync(u, "Padre", EstadoContenido.Aprobado);
        padre.Categorias.Add(accion);
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(padre);
        await s.CrearVideojuegoAsync(u, "Sin categoría", EstadoContenido.Aprobado);

        await using IUnitOfWork uow = s.NuevaSesion();
        var service = new VideojuegoService(uow);
        Assert.Equal(new[] { nieto.Id, padre.Id }, (await service.BuscarAsync(null, accion.Id, OrdenVideojuegos.Popular)).Select(v => v.Id).Order());
        Assert.Equal(new[] { nieto.Id }, (await service.BuscarAsync(null, shooter.Id, OrdenVideojuegos.Popular)).Select(v => v.Id));
        Assert.Equal(3, (await service.BuscarAsync(null, 999, OrdenVideojuegos.Popular)).Count);
    }

    [Theory]
    [InlineData(OrdenVideojuegos.Popular, "A")]
    [InlineData(OrdenVideojuegos.Valorado, "B")]
    [InlineData(OrdenVideojuegos.Recientes, "C")]
    public async Task Buscar_OrdenaSegunElCriterio(OrdenVideojuegos orden, string primero)
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        foreach (var (titulo, meGusta, media, dias) in new[] { ("A", 9, 1f, 20), ("B", 1, 9f, 10), ("C", 5, 5f, 1) })
        {
            Videojuego v = await s.CrearVideojuegoAsync(u, titulo, EstadoContenido.Aprobado, DateTime.Now.AddDays(-dias));
            v.NumeroMeGusta = meGusta;
            v.PuntuacionMedia = media;
            await s.UnitOfWork.VideojuegoRepository.SaveAsync(v);
        }

        Assert.Equal(primero, (await new VideojuegoService(s.UnitOfWork).BuscarAsync(null, null, orden))[0].Titulo);
    }

    // ======================= Favoritos =======================

    [Fact]
    public async Task AlternarFavorito_AnadeYDespuesQuita()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario fan = await s.CrearUsuarioAsync("Fan");
        Usuario otro = await s.CrearUsuarioAsync("Otro");
        Videojuego v = await s.CrearVideojuegoAsync(otro);
        await s.ContenidoUseCase.AlternarFavoritoAsync(v.Id, otro.Id);

        Assert.True(await s.ContenidoUseCase.AlternarFavoritoAsync(v.Id, fan.Id));
        await using (IUnitOfWork uow = s.NuevaSesion())
            Assert.Equal(new[] { fan.Id, otro.Id }, (await uow.ContenidoRepository.ReadAsync(v.Id))!.UsuarioFavorito.Select(u => u.Id).Order());

        Assert.False(await s.ContenidoUseCase.AlternarFavoritoAsync(v.Id, fan.Id));
        await using (IUnitOfWork uow = s.NuevaSesion())
            Assert.Equal(new[] { otro.Id }, (await uow.ContenidoRepository.ReadAsync(v.Id))!.UsuarioFavorito.Select(u => u.Id));
    }

    [Fact]
    public async Task AlternarFavorito_ContenidoOUsuarioInexistente_LanzaExcepcion()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Fan");
        Videojuego v = await s.CrearVideojuegoAsync(u);

        await Assert.ThrowsAsync<ModelException>(() => s.ContenidoUseCase.AlternarFavoritoAsync(999, u.Id));
        await Assert.ThrowsAsync<ModelException>(() => s.ContenidoUseCase.AlternarFavoritoAsync(v.Id, 999));
    }

    [Fact]
    public async Task FindFavoritos_OrdenaPorTituloYOcultaLosQueElUsuarioNoPuedeVer()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario fan = await s.CrearUsuarioAsync("Fan");
        Usuario moderador = await s.CrearUsuarioAsync("Mod", Rol.Moderador);
        Videojuego zeta = await s.CrearVideojuegoAsync(autor, "Zeta", EstadoContenido.Aprobado);
        Videojuego alfa = await s.CrearVideojuegoAsync(autor, "alfa", EstadoContenido.Aprobado);
        Videojuego oculto = await s.CrearVideojuegoAsync(autor, "Oculto");
        await s.CrearVideojuegoAsync(autor, "No favorito", EstadoContenido.Aprobado);
        foreach (Videojuego v in new[] { zeta, alfa, oculto })
            foreach (Usuario u in new[] { fan, moderador, autor })
                await s.ContenidoUseCase.AlternarFavoritoAsync(v.Id, u.Id);

        var service = new VideojuegoService(s.UnitOfWork);
        Assert.Equal(new[] { alfa.Id, zeta.Id }, (await service.FindFavoritosAsync(fan.Id)).Select(v => v.Id));
        Assert.Equal(new[] { alfa.Id, oculto.Id, zeta.Id }, (await service.FindFavoritosAsync(moderador.Id)).Select(v => v.Id));
        Assert.Equal(new[] { alfa.Id, oculto.Id, zeta.Id }, (await service.FindFavoritosAsync(autor.Id)).Select(v => v.Id));
    }

    // ======================= Borrado de ficha =======================

    /// <summary>Videojuego rechazado con todas las relaciones que impedirían borrarlo.</summary>
    private static async Task<Videojuego> CrearVideojuegoCompletoAsync(WikiGamesScenario s, Usuario autor, Usuario moderador)
    {
        Videojuego v = await s.CrearVideojuegoAsync(autor, "Completo");
        v.Categorias.Add(await new CategoriaService(s.UnitOfWork).NewAsync("RPG"));
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(v);
        await s.VideojuegoUseCase.RechazarVideojuegoAsync(v.Id, "Motivo", moderador.Id);
        await s.ValoracionUseCase.NewAsync("ok", 5f, moderador.Id, v.Id);
        TemaConversacion tema = await s.CrearTemaAsync(v, moderador);
        Comentario comentario = await s.CrearComentarioAsync(tema, moderador);
        Comentario respuesta = await s.CrearComentarioAsync(tema, autor, "Respuesta");
        await s.ComentarioUseCase.AddRespuestaTransactionAsync(comentario.Id, new[] { respuesta.Id });
        await s.ContenidoUseCase.DarMeGustaAsync(v.Id, moderador.Id);
        await s.ContenidoUseCase.DarMeGustaAsync(comentario.Id, autor.Id);
        await s.ContenidoUseCase.AlternarFavoritoAsync(v.Id, moderador.Id);
        Denuncia denuncia = await s.CrearDenunciaAsync(moderador, EstadoContenido.Pendiente);
        await new DenunciaService(s.UnitOfWork).AddContenidoDenunciadoAsync(denuncia.Id, v.Id);
        await new AccionSistemaService(s.UnitOfWork).NewAsync(DateTime.Now, "Acción", moderador.Id, v.Id);
        return v;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EliminarFicha_PorAdministrador_BorraTodoLoAsociadoYSoloAvisaSiEsDeOtro(bool esSuyo)
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario moderador = await s.CrearUsuarioAsync("Mod", Rol.Moderador);
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Videojuego v = await CrearVideojuegoCompletoAsync(s, esSuyo ? admin : autor, moderador);
        Videojuego ajeno = await s.CrearVideojuegoAsync(autor, "Ajeno");
        int avisosAntes = (await s.LeerNotificacionesAsync()).Count;

        // Como en la web: la petición de borrado abre su propia sesión.
        await using (IUnitOfWork peticion = s.NuevaSesion())
            await new Application.UseCases.Videojuego.VideojuegoUseCase(peticion, s.Utils)
                .EliminarFichaAsync(v.Id, admin.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Assert.Equal(new[] { ajeno.Id }, (await uow.ContenidoRepository.ReadAllAsync()).Select(c => c.Id));
        Assert.Empty(await uow.RechazoRepository.ReadAllAsync());
        Assert.Empty(await uow.AccionSistemaRepository.ReadAllAsync());
        Assert.Null(Assert.Single(await uow.DenunciaRepository.ReadAllAsync()).ContenidoDenunciado);
        Assert.Single(await uow.CategoriaRepository.ReadAllAsync());
        Assert.Equal(3, (await uow.UsuarioRepository.ReadAllAsync()).Count);
        Assert.Equal(esSuyo ? 0 : 1, (await s.LeerNotificacionesAsync()).Count - avisosAntes);
    }

    [Fact]
    public async Task EliminarFicha_NiElAutorNiUnModerador_LanzaExcepcionYNoBorraNada()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario autor = await s.CrearUsuarioAsync("Autor");
        Usuario moderador = await s.CrearUsuarioAsync("Mod", Rol.Moderador);
        Videojuego v = await CrearVideojuegoCompletoAsync(s, autor, moderador);

        await Assert.ThrowsAsync<ModelException>(() => s.VideojuegoUseCase.EliminarFichaAsync(v.Id, autor.Id));
        await Assert.ThrowsAsync<ModelException>(() => s.VideojuegoUseCase.EliminarFichaAsync(v.Id, moderador.Id));

        await using IUnitOfWork uow = s.NuevaSesion();
        Videojuego leido = (await uow.VideojuegoRepository.ReadAsync(v.Id))!;
        Assert.Single(leido.Temas);
        Assert.Single(leido.Valoraciones);
        Assert.Single(leido.UsuarioFavorito);
    }
}
