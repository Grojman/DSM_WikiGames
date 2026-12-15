using System.ComponentModel.DataAnnotations;

namespace WikiGames.Web.ViewModels;

public sealed class UsuarioViewModel : IValidatableObject
{
    /*PROTECTED REGION ID(UsuarioViewModel_generated) START*/
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes indicar {0}.")]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    [UIHint("HariaPassword")]
    [System.Text.Json.Serialization.JsonIgnore]
    public string? Password { get; set; }

    [EnumDataType(typeof(WikiGames.Domain.Enums.Rol), ErrorMessage = "El valor de {0} no es válido.")]
    public WikiGames.Domain.Enums.Rol RolUsuario { get; set; }



    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in ValidateAdditional(validationContext)) yield return result;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(UsuarioViewModel_manual) ENABLED START*/
    // Add custom properties and validation here.
    // Página Lista de usuarios: estadísticas calculadas en el servidor. Solo lectura.
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public int NumeroVideojuegos { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public int NumeroDenunciasRecibidas { get; set; }

    // Registro: el usuario pide ser administrador. La cuenta se crea igualmente como usuario
    // normal y la solicitud queda pendiente hasta que un administrador la acepte o la rechace.
    [System.ComponentModel.DataAnnotations.Display(Name = "Solicitar ser administrador")]
    public bool SolicitaAdmin { get; set; }
    private IEnumerable<ValidationResult> ValidateAdditional(ValidationContext validationContext)
    {
        yield break;
    }

    /*PROTECTED REGION END*/
}
