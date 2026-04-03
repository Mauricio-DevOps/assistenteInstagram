using System.ComponentModel.DataAnnotations;

namespace AssistenteInstagram.Web.ViewModels;

public sealed class LoginViewModel
{
    [Required]
    [Display(Name = "Usuário")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Senha")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Permanecer conectado")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
