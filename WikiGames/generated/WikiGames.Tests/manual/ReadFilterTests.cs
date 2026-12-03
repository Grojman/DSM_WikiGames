using WikiGames.Application.Services;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;

namespace WikiGames.Tests.Manual;

/// <summary>
/// Ejecuta los ReadFilter del TDM contra una base de datos SQLite real, con datos que deben entrar y
/// datos que deben quedar fuera (o en otro orden). FindPopulares, FindByTipoUsuario y FindBYUserLiked
/// están en CustomOperationTests.
/// </summary>
public sealed class ReadFilterTests
{
    private static int[] Ids(IEnumerable<Contenido> contenidos) => contenidos.Select(c => c.Id).ToArray();

    private static async Task ConMeGustaAsync(WikiGamesScenario s, Videojuego videojuego, int numero)
    {
        videojuego.NumeroMeGusta = numero;
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(videojuego);
    }

    // ======================= Usuario =======================

    [Fact]
    public async Task UsuarioFindByNameLinQ_DevuelveLosQueContienenElTexto()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario mariana = await s.CrearUsuarioAsync("Mariana");
        Usuario marina = await s.CrearUsuarioAsync("Marina");
        await s.CrearUsuarioAsync("Pablo");
        var service = new UsuarioService(s.UnitOfWork);

        Assert.Equal(new[] { mariana.Id, marina.Id }, (await service.FindByNameLinQAsync("Mari")).Select(u => u.Id).Order());
        Assert.Empty(await service.FindByNameLinQAsync("Zoe"));
    }

    // ======================= Videojuego =======================

    [Fact]
    public async Task VideojuegoFindByNombre_BuscaEnElTituloYNoEnLaDescripcion()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego encontrado = await s.CrearVideojuegoAsync(u, "Neon Rush");
        Videojuego otro = await s.CrearVideojuegoAsync(u, "Pixel Jump");
        otro.Texto = "Parecido a Neon Rush";
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(otro);
        var service = new VideojuegoService(s.UnitOfWork);

        Assert.Equal(new[] { encontrado.Id }, Ids(await service.FindByNombreAsync("Neon")));
        Assert.Empty(await service.FindByNombreAsync("Inexistente"));
    }

    [Fact]
    public async Task VideojuegoFindByCategoria_ExigeElNombreExactoDeLaCategoria()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        var categorias = new CategoriaService(s.UnitOfWork);
        Categoria rpg = await categorias.NewAsync("RPG");
        Categoria rpgAccion = await categorias.NewAsync("RPG de acción");
        Videojuego deRpg = await s.CrearVideojuegoAsync(u, "DeRpg");
        Videojuego deAccion = await s.CrearVideojuegoAsync(u, "DeAccion");
        await s.CrearVideojuegoAsync(u, "SinCategoria");
        deRpg.Categorias.Add(rpg);
        deAccion.Categorias.Add(rpgAccion);
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(deRpg);
        await s.UnitOfWork.VideojuegoRepository.SaveAsync(deAccion);

        Assert.Equal(new[] { deRpg.Id }, Ids(await new VideojuegoService(s.UnitOfWork).FindByCategoriaAsync("RPG")));
    }

    [Fact]
    public async Task VideojuegoFindRecientes_SoloUltimaSemanaDelMasNuevoAlMasAntiguo()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego hace5 = await s.CrearVideojuegoAsync(u, "Hace5", fecha: DateTime.Now.AddDays(-5));
        await s.CrearVideojuegoAsync(u, "Hace10", fecha: DateTime.Now.AddDays(-10));
        Videojuego hace1 = await s.CrearVideojuegoAsync(u, "Hace1", fecha: DateTime.Now.AddDays(-1));

        Assert.Equal(new[] { hace1.Id, hace5.Id }, Ids(await new VideojuegoService(s.UnitOfWork).FindRecientesAsync()));
    }

    [Fact]
    public async Task VideojuegoFindAntiguos_OrdenaDelMasAntiguoAlMasNuevo()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego medio = await s.CrearVideojuegoAsync(u, "Medio", fecha: DateTime.Now.AddDays(-10));
        Videojuego nuevo = await s.CrearVideojuegoAsync(u, "Nuevo", fecha: DateTime.Now);
        Videojuego antiguo = await s.CrearVideojuegoAsync(u, "Antiguo", fecha: DateTime.Now.AddDays(-30));

        Assert.Equal(new[] { antiguo.Id, medio.Id, nuevo.Id }, Ids(await new VideojuegoService(s.UnitOfWork).FindAntiguosAsync()));
    }

    [Fact]
    public async Task VideojuegoFindByMeGusta_OrdenaDeMasAMenosMeGusta()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego dos = await s.CrearVideojuegoAsync(u, "Dos");
        Videojuego nueve = await s.CrearVideojuegoAsync(u, "Nueve");
        Videojuego cinco = await s.CrearVideojuegoAsync(u, "Cinco");
        await ConMeGustaAsync(s, dos, 2);
        await ConMeGustaAsync(s, nueve, 9);
        await ConMeGustaAsync(s, cinco, 5);

        Assert.Equal(new[] { nueve.Id, cinco.Id, dos.Id }, Ids(await new VideojuegoService(s.UnitOfWork).FindByMeGustaAsync()));
    }

    // ======================= Categoria =======================

    [Fact]
    public async Task CategoriaFindByNameLinQ_DevuelveLasQueContienenElTexto()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        var service = new CategoriaService(s.UnitOfWork);
        Categoria rpg = await service.NewAsync("RPG");
        Categoria rpgAccion = await service.NewAsync("RPG de acción");
        await service.NewAsync("Estrategia");

        Assert.Equal(new[] { rpg.Id, rpgAccion.Id }, (await service.FindByNameLinQAsync("RPG")).Select(c => c.Id).Order());
    }

    // ======================= TemaConversacion =======================

    [Fact]
    public async Task TemaFindByTitulo_BuscaEnElTituloYNoEnElTexto()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(u);
        var service = new TemaConversacionService(s.UnitOfWork);
        TemaConversacion encontrado = await service.NewAsync("Texto", DateTime.Now, 0, "Guía de inicio", v.Id, u.Id);
        await service.NewAsync("Busco una Guía", DateTime.Now, 0, "Récords", v.Id, u.Id);

        Assert.Equal(new[] { encontrado.Id }, Ids(await service.FindByTituloAsync("Guía")));
    }

    [Fact]
    public async Task TemaFindByRecientes_SoloUltimaSemanaDelMasNuevoAlMasAntiguo()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(u);
        TemaConversacion hace5 = await s.CrearTemaAsync(v, u, DateTime.Now.AddDays(-5));
        await s.CrearTemaAsync(v, u, DateTime.Now.AddDays(-10));
        TemaConversacion hace1 = await s.CrearTemaAsync(v, u, DateTime.Now.AddDays(-1));

        Assert.Equal(new[] { hace1.Id, hace5.Id }, Ids(await new TemaConversacionService(s.UnitOfWork).FindByRecientesAsync()));
    }

    // ======================= Valoracion =======================

    private static async Task<(Valoracion Cinco, Valoracion Nueve, Valoracion Dos)> CrearValoracionesAsync(WikiGamesScenario s)
    {
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(u);
        return (await s.ValoracionUseCase.NewAsync("cinco", 5f, u.Id, v.Id),
                await s.ValoracionUseCase.NewAsync("nueve", 9f, u.Id, v.Id),
                await s.ValoracionUseCase.NewAsync("dos", 2f, u.Id, v.Id));
    }

    [Fact]
    public async Task ValoracionFindByPuntuacion_DevuelveSoloLaPuntuacionExacta()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        var (_, nueve, _) = await CrearValoracionesAsync(s);
        var service = new ValoracionService(s.UnitOfWork);

        Assert.Equal(new[] { nueve.Id }, Ids(await service.FindByPuntuacionAsync(9f)));
        Assert.Empty(await service.FindByPuntuacionAsync(7f));
    }

    [Fact]
    public async Task ValoracionFindPeores_OrdenaDeMenorAMayor()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        var (cinco, nueve, dos) = await CrearValoracionesAsync(s);

        Assert.Equal(new[] { dos.Id, cinco.Id, nueve.Id }, Ids(await new ValoracionService(s.UnitOfWork).FindPeoresAsync()));
    }

    [Fact]
    public async Task ValoracionFindMejores_OrdenaDeMayorAMenor()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        var (cinco, nueve, dos) = await CrearValoracionesAsync(s);

        Assert.Equal(new[] { nueve.Id, cinco.Id, dos.Id }, Ids(await new ValoracionService(s.UnitOfWork).FindMejoresAsync()));
    }

    // ======================= AccionSistema y Notificacion =======================

    [Fact]
    public async Task AccionSistemaFindByFechaLinQ_DevuelveSoloLasDeEseDia()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(u);
        var service = new AccionSistemaService(s.UnitOfWork);
        AccionSistema delDia = await service.NewAsync(new DateTime(2026, 3, 10), "Del día", u.Id, v.Id);
        await service.NewAsync(new DateTime(2026, 3, 11), "Del siguiente", u.Id, v.Id);

        Assert.Equal(new[] { delDia.Id }, (await service.FindByFechaLinQAsync(new DateTime(2026, 3, 10))).Select(a => a.Id));
        Assert.Empty(await service.FindByFechaLinQAsync(new DateTime(2026, 3, 12)));
    }

    [Fact]
    public async Task NotificacionFindByFecha_DevuelveSoloLasDeEseDia()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Notificacion delDia = await s.NotificacionUseCase.NewAsync("Del día", new DateTime(2026, 3, 10), new[] { u.Id });
        await s.NotificacionUseCase.NewAsync("Del siguiente", new DateTime(2026, 3, 11), new[] { u.Id });
        var service = new NotificacionService(s.UnitOfWork);

        Assert.Equal(new[] { delDia.Id }, (await service.FindByFechaAsync(new DateTime(2026, 3, 10))).Select(n => n.Id));
        Assert.Empty(await service.FindByFechaAsync(new DateTime(2026, 3, 12)));
    }

    // ======================= Contenido =======================

    [Fact]
    public async Task ContenidoFindByTextoLinQ_EncuentraCualquierTipoDeContenido()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego v = await s.CrearVideojuegoAsync(u, "Dragones");
        TemaConversacion tema = await s.CrearTemaAsync(v, u);
        Comentario comentario = await s.CrearComentarioAsync(tema, u, "Me gustan los Dragones");

        Assert.Equal(new[] { v.Id, comentario.Id }.Order(), Ids(await new ContenidoService(s.UnitOfWork).FindByTextoLinQAsync("Dragones")).Order());
    }

    [Fact]
    public async Task ContenidoFindOrderByFecha_OrdenaDelMasNuevoAlMasAntiguo()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego medio = await s.CrearVideojuegoAsync(u, "Medio", fecha: DateTime.Now.AddDays(-10));
        TemaConversacion nuevo = await s.CrearTemaAsync(medio, u, DateTime.Now);
        Videojuego antiguo = await s.CrearVideojuegoAsync(u, "Antiguo", fecha: DateTime.Now.AddDays(-30));

        Assert.Equal(new[] { nuevo.Id, medio.Id, antiguo.Id }, Ids(await new ContenidoService(s.UnitOfWork).FindOrderByFechaAsync()));
    }

    [Fact]
    public async Task ContenidoFindOrderMeGusta_OrdenaDeMasAMenosMeGusta()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego uno = await s.CrearVideojuegoAsync(u, "Uno");
        Videojuego ocho = await s.CrearVideojuegoAsync(u, "Ocho");
        Videojuego cuatro = await s.CrearVideojuegoAsync(u, "Cuatro");
        await ConMeGustaAsync(s, uno, 1);
        await ConMeGustaAsync(s, ocho, 8);
        await ConMeGustaAsync(s, cuatro, 4);

        Assert.Equal(new[] { ocho.Id, cuatro.Id, uno.Id }, Ids(await new ContenidoService(s.UnitOfWork).FindOrderMeGustaAsync()));
    }
}
