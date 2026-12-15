using Microsoft.Extensions.Configuration;
using WikiGames.Application.Abstractions;
using WikiGames.Application.Exceptions;
using WikiGames.Application.Services;
using WikiGames.Domain.Entities;
using WikiGames.Domain.Enums;
using WikiGames.Infrastructure.Utils.Manual;

namespace WikiGames.Tests.Manual;

/// <summary>
/// Filtro por fecha de la portada (año / mes / día / rango), solicitudes para ser administrador
/// y activación del envío de correos.
/// </summary>
public sealed class MejorasTests
{
    // ======================= FiltroFecha =======================

    [Fact]
    public void FiltroFecha_ModalidadesProducenIntervalosSemiabiertos()
    {
        var anio = FiltroFecha.Anio(2025);
        Assert.Equal((new DateTime(2025, 1, 1), new DateTime(2026, 1, 1)), (anio.Desde, anio.Hasta));

        var mes = FiltroFecha.Mes(2024, 2);
        Assert.Equal((new DateTime(2024, 2, 1), new DateTime(2024, 3, 1)), (mes.Desde, mes.Hasta));

        var dia = FiltroFecha.Dia(new DateTime(2025, 3, 10, 18, 30, 0));
        Assert.Equal((new DateTime(2025, 3, 10), new DateTime(2025, 3, 11)), (dia.Desde, dia.Hasta));

        // Rango con ambos extremos incluidos y llegados al revés.
        var rango = FiltroFecha.Rango(new DateTime(2025, 3, 20), new DateTime(2025, 3, 10));
        Assert.Equal((new DateTime(2025, 3, 10), new DateTime(2025, 3, 21)), (rango.Desde, rango.Hasta));
        Assert.True(rango.Contiene(new DateTime(2025, 3, 20, 23, 59, 0)));
        Assert.False(rango.Contiene(new DateTime(2025, 3, 21)));
    }

    [Fact]
    public void FiltroFecha_RangoAbiertoPorUnLadoYValoresInvalidos()
    {
        var desde = FiltroFecha.Rango(new DateTime(2025, 1, 1), null);
        Assert.Equal(DateTime.MaxValue, desde.Hasta);
        var hasta = FiltroFecha.Rango(null, new DateTime(2025, 1, 1));
        Assert.Equal(DateTime.MinValue, hasta.Desde);

        Assert.Throws<ArgumentException>(() => FiltroFecha.Rango(null, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => FiltroFecha.Mes(2025, 13));
        Assert.Throws<ArgumentOutOfRangeException>(() => FiltroFecha.Anio(0));
    }

    [Fact]
    public async Task Buscar_PorAnioMesDiaYRango()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego ene24 = await s.CrearVideojuegoAsync(u, "Enero 2024", EstadoContenido.Aprobado, new DateTime(2024, 1, 15));
        Videojuego mar25 = await s.CrearVideojuegoAsync(u, "Marzo 2025", EstadoContenido.Aprobado, new DateTime(2025, 3, 10));
        Videojuego mar25b = await s.CrearVideojuegoAsync(u, "Marzo 2025 B", EstadoContenido.Aprobado, new DateTime(2025, 3, 31));
        Videojuego abr25 = await s.CrearVideojuegoAsync(u, "Abril 2025", EstadoContenido.Aprobado, new DateTime(2025, 4, 1));
        await s.CrearVideojuegoAsync(u, "Pendiente 2025", EstadoContenido.Pendiente, new DateTime(2025, 3, 10));

        await using IUnitOfWork uow = s.NuevaSesion();
        var service = new VideojuegoService(uow);
        async Task<int[]> Ids(FiltroFecha f) =>
            (await service.BuscarAsync(null, f, null, OrdenVideojuegos.Popular)).Select(v => v.Id).Order().ToArray();

        Assert.Equal(new[] { mar25.Id, mar25b.Id, abr25.Id }.Order(), await Ids(FiltroFecha.Anio(2025)));
        Assert.Equal(new[] { mar25.Id, mar25b.Id }.Order(), await Ids(FiltroFecha.Mes(2025, 3)));
        Assert.Equal(new[] { mar25.Id }, await Ids(FiltroFecha.Dia(new DateTime(2025, 3, 10))));
        // Ambos extremos incluidos.
        Assert.Equal(new[] { mar25b.Id, abr25.Id }.Order(), await Ids(FiltroFecha.Rango(new DateTime(2025, 3, 31), new DateTime(2025, 4, 1))));
        // Abierto por arriba / por abajo.
        Assert.Equal(new[] { abr25.Id }, await Ids(FiltroFecha.Rango(new DateTime(2025, 4, 1), null)));
        Assert.Equal(new[] { ene24.Id }, await Ids(FiltroFecha.Rango(null, new DateTime(2024, 12, 31))));
        Assert.Empty(await Ids(FiltroFecha.Anio(2023)));
    }

    [Fact]
    public async Task FindByFechaEntre_LimiteSuperiorExcluido()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario u = await s.CrearUsuarioAsync("Autor");
        Videojuego dentro = await s.CrearVideojuegoAsync(u, "Dentro", EstadoContenido.Aprobado, new DateTime(2025, 5, 1));
        await s.CrearVideojuegoAsync(u, "Fuera", EstadoContenido.Aprobado, new DateTime(2025, 5, 2));

        var resultado = await new VideojuegoService(s.UnitOfWork).FindByFechaEntreAsync(new DateTime(2025, 5, 1), new DateTime(2025, 5, 2));

        Assert.Equal(new[] { dentro.Id }, resultado.Select(v => v.Id));
    }

    // ======================= Solicitud de administrador =======================

    [Fact]
    public async Task SolicitarAdministrador_MarcaLaSolicitudYAvisaATodosLosAdministradores()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario admin1 = await s.CrearUsuarioAsync("Admin1", Rol.Administrador);
        Usuario admin2 = await s.CrearUsuarioAsync("Admin2", Rol.Administrador);
        Usuario nuevo = await s.CrearUsuarioAsync("Nuevo");

        await s.UsuarioUseCase.SolicitarAdministradorAsync(nuevo.Id);

        await using IUnitOfWork uow = s.NuevaSesion();
        Usuario leido = (await uow.UsuarioRepository.ReadAsync(nuevo.Id))!;
        Assert.True(leido.SolicitaAdmin);
        Assert.Equal(Rol.Registrado, leido.RolUsuario);   // la cuenta sigue siendo de usuario normal
        Assert.Equal(new[] { nuevo.Id }, (await uow.UsuarioRepository.FindSolicitudesAdministradorAsync()).Select(x => x.Id));

        var aviso = Assert.Single(await s.LeerNotificacionesAsync());
        Assert.Contains("Nuevo", aviso.Texto);
        Assert.Equal(new[] { admin1.Id, admin2.Id }, aviso.Notificados.Order());
        Assert.Equal(2, s.Email.Enviados.Count);           // y por correo a cada administrador
    }

    [Fact]
    public async Task SolicitarAdministrador_YaAdministradorOYaPendiente_LanzaExcepcion()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Usuario nuevo = await s.CrearUsuarioAsync("Nuevo");
        await s.UsuarioUseCase.SolicitarAdministradorAsync(nuevo.Id);

        await Assert.ThrowsAsync<ModelException>(() => s.UsuarioUseCase.SolicitarAdministradorAsync(admin.Id));
        await Assert.ThrowsAsync<ModelException>(() => s.UsuarioUseCase.SolicitarAdministradorAsync(nuevo.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResolverSolicitud_AceptarPromueveRechazarConservaLaCuentaYSiempreNotifica(bool aceptar)
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Usuario nuevo = await s.CrearUsuarioAsync("Nuevo");
        await s.UsuarioUseCase.SolicitarAdministradorAsync(nuevo.Id);
        int avisosAntes = (await s.LeerNotificacionesAsync()).Count;

        await using (IUnitOfWork peticion = s.NuevaSesion())
            await new Application.UseCases.Usuario.UsuarioUseCase(peticion, s.Utils)
                .ResolverSolicitudAdministradorAsync(nuevo.Id, admin.Id, aceptar);

        await using IUnitOfWork uow = s.NuevaSesion();
        Usuario leido = Assert.IsType<Usuario>(await uow.UsuarioRepository.ReadAsync(nuevo.Id)); // nunca se elimina
        Assert.False(leido.SolicitaAdmin);
        Assert.Equal(aceptar ? Rol.Administrador : Rol.Registrado, leido.RolUsuario);
        Assert.Empty(await uow.UsuarioRepository.FindSolicitudesAdministradorAsync());

        var avisos = await s.LeerNotificacionesAsync();
        Assert.Equal(avisosAntes + 1, avisos.Count);
        var resultado = avisos.Single(n => n.Notificados.SequenceEqual(new[] { nuevo.Id }));
        Assert.Contains(aceptar ? "aceptada" : "rechazada", resultado.Texto);
    }

    [Fact]
    public async Task ResolverSolicitud_SinSolicitudONoAdministrador_LanzaExcepcion()
    {
        await using var s = await WikiGamesScenario.CreateAsync();
        Usuario admin = await s.CrearUsuarioAsync("Admin", Rol.Administrador);
        Usuario mod = await s.CrearUsuarioAsync("Mod", Rol.Moderador);
        Usuario nuevo = await s.CrearUsuarioAsync("Nuevo");

        await Assert.ThrowsAsync<ModelException>(() => s.UsuarioUseCase.ResolverSolicitudAdministradorAsync(nuevo.Id, admin.Id, true));
        await s.UsuarioUseCase.SolicitarAdministradorAsync(nuevo.Id);
        await Assert.ThrowsAsync<ModelException>(() => s.UsuarioUseCase.ResolverSolicitudAdministradorAsync(nuevo.Id, mod.Id, true));
    }

    // ======================= Correo =======================

    [Fact]
    public void SmtpSettings_SoloSeActivaConHostConfiguradoOEnabledExplicito()
    {
        Assert.False(SmtpSettings.FromConfiguration(null).Enabled);
        Assert.False(SmtpSettings.FromConfiguration(new ConfigurationBuilder().Build()).Enabled);

        IConfiguration conHost = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Smtp:Host"] = "smtp.prueba.local" })
            .Build();
        Assert.True(SmtpSettings.FromConfiguration(conHost).Enabled);

        IConfiguration desactivado = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Smtp:Host"] = "smtp.prueba.local", ["Smtp:Enabled"] = "false", ["Smtp:TimeoutMs"] = "2500" })
            .Build();
        SmtpSettings settings = SmtpSettings.FromConfiguration(desactivado);
        Assert.False(settings.Enabled);
        Assert.Equal(2500, settings.TimeoutMs);
    }

    [Fact]
    public async Task EmailService_Desactivado_NoIntentaConectar()
    {
        var service = new EmailService(new SmtpSettings { Enabled = false, Host = "127.0.0.1", Port = 1 });

        Assert.False(await service.SendEmailAsync("alguien@wikigames.test", "Asunto", "Cuerpo"));
    }
}
