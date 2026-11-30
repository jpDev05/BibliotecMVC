
using System.ComponentModel.DataAnnotations;

namespace  Projeto_Bibliotec_MVC.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "O campo Email é obrigatório.")]
    [EmailAddress(ErrorMessage = "O email não é válido.")]
    public string Email { get; set; } = null!;
    
    [Required(ErrorMessage = "O campo Senha é obrigatório.")]
    public string Senha { get; set; } = null!;
}