using Microsoft.Extensions.Configuration;

namespace WikiGames.Infrastructure.Utils.Manual;

/// <summary>
/// Configuración SMTP. Se lee de la sección "Smtp" de appsettings.json (o de user-secrets /
/// variables de entorno Smtp__Host, Smtp__Password...); si falta algún valor se usan estos
/// valores de ejemplo. Sin "Smtp:Host" configurado el envío queda desactivado (Enabled = false)
/// para no bloquear las peticiones intentando conectar con el servidor de ejemplo.
/// </summary>
public sealed class SmtpSettings
{
    public bool Enabled { get; set; } = true;
    /// <summary>Tiempo máximo de cada envío, en milisegundos.</summary>
    public int TimeoutMs { get; set; } = 10000;
    public string Host { get; set; } = "smtp.example.com";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string User { get; set; } = "wikigames@example.com";
    public string Password { get; set; } = "cambiar-esta-contrasena";
    public string FromAddress { get; set; } = "wikigames@example.com";
    public string FromName { get; set; } = "WikiGames";

    public static SmtpSettings FromConfiguration(IConfiguration? configuration)
    {
        var settings = new SmtpSettings { Enabled = false };
        if (configuration is null)
        {
            return settings;
        }

        IConfigurationSection section = configuration.GetSection("Smtp");
        settings.Enabled = bool.TryParse(section["Enabled"], out bool enabled) ? enabled : !string.IsNullOrWhiteSpace(section["Host"]);
        settings.TimeoutMs = int.TryParse(section["TimeoutMs"], out int timeout) && timeout > 0 ? timeout : settings.TimeoutMs;
        settings.Host = section["Host"] ?? settings.Host;
        settings.Port = int.TryParse(section["Port"], out int port) ? port : settings.Port;
        settings.EnableSsl = bool.TryParse(section["EnableSsl"], out bool ssl) ? ssl : settings.EnableSsl;
        settings.User = section["User"] ?? settings.User;
        settings.Password = section["Password"] ?? settings.Password;
        settings.FromAddress = section["FromAddress"] ?? settings.FromAddress;
        settings.FromName = section["FromName"] ?? settings.FromName;
        return settings;
    }
}
