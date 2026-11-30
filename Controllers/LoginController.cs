
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;
using Projeto_Bibliotec_MVC.ViewModels;

namespace Projeto_Bibliotec_MVC.Controllers;

public class LoginController : Controller
{

    // permite consultar e manipular os dados do banco
    private readonly AppDbContext _context;
    // permite gerar e validar o hash com senha
    private readonly IPasswordHasher<Usuario> _passwordHasher;


    public LoginController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Busca o usuario no banco de dados com base no email fornecido e que não esteja marcado como excluido
        // O método FirstOrDefaultAsync retorna o primeiro usuário que corresponde à condição especificada ou null se nenhum usuário for encontrado.
        // A expressão lambda u => u.Email == model.Email && u.Excluido == false é usada para filtrar os usuários com base no email fornecido e no status de exclusão.
        // O operador await é usado para aguardar a conclusão da operação assíncrona de busca no banco de dados, permitindo que o thread atual continue executando outras tarefas enquanto a operação está em andamento.
        Usuario? usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Email == model.Email && u.Excluido == false);

        if (usuario == null)
        {
            ModelState.AddModelError("", "Email ou senha inválidos.");
            return View(model);
        }

        var resultado = _passwordHasher.VerifyHashedPassword(
            usuario,// O primeiro parâmetro é o objeto do usuário que está sendo verificado. Ele é necessário para que o método possa acessar informações relevantes sobre o usuário, como a senha armazenada no banco de dados.
            usuario.Senha,// O segundo parâmetro é a senha armazenada no banco de dados, que é o hash da senha do usuário. Esse valor é usado para comparar com a senha fornecida pelo usuário durante o login.
            model.Senha);// O terceiro parâmetro é a senha fornecida pelo usuário durante o login. Essa senha é comparada com a senha armazenada no banco de dados para verificar se são iguais.

        if (resultado == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Email ou senha inválidos.");
            return View(model);
        }


        // Se a senha fornecida pelo usuário for válida, o código dentro do bloco if será executado. Nesse caso, a senha fornecida pelo usuário será re-hashada e atualizada no banco de dados. Isso é feito para garantir que a senha armazenada no banco de dados esteja sempre atualizada e segura.
        if (resultado == PasswordVerificationResult.Success)
        {
            // Re-hash da senha fornecida pelo usuário e atualização no banco de dados
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);
            _context.Update(usuario);
            await _context.SaveChangesAsync();
        }


        // Verifica se o usuário é um administrador, consultando a tabela Administrador no banco de dados. O método AnyAsync é usado para verificar se existe algum registro na tabela Administrador que corresponda ao Id do usuário atual. Se existir, significa que o usuário é um administrador.
        bool admnistrador = await _context.Administrador.AnyAsync(a => a.IdAdministrador == usuario.IdUsuario);

        bool aluno = await _context.Aluno.AnyAsync(a => a.IdAluno == usuario.IdUsuario);

        string? tipoUsuario = admnistrador ? "Administrador" : aluno ? "Aluno" : null;


        // claims são declarações sobre o usuário que podem ser usadas para armazenar informações adicionais, como nome, email e tipo de usuário. Essas informações podem ser usadas posteriormente para personalizar a experiência do usuário ou para fins de autorização.
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nome),
            new Claim(ClaimTypes.Email, usuario.Email),
            new Claim(ClaimTypes.Role, tipoUsuario ?? string.Empty)
        };

        // Cria uma identidade de autenticação usando as claims do usuário e o esquema de autenticação baseado em cookies. A ClaimsIdentity representa a identidade do usuário e contém as informações sobre o usuário, como suas claims. O CookieAuthenticationDefaults.AuthenticationScheme é usado para especificar que a autenticação será baseada em cookies.  
        var identidade = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identidade);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        // O método SignOutAsync é chamado para encerrar a sessão do usuário e remover o cookie de autenticação. Isso efetivamente desconecta o usuário do sistema.
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Login");
    }

    

}
