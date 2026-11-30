
using Bibliotec_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;

namespace Bibliotec_MVC.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class UsuarioController : Controller
    {
        private readonly AppDbContext _context;

        private readonly IWebHostEnvironment _environment;

        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public UsuarioController(AppDbContext context, IWebHostEnvironment environment, IPasswordHasher<Usuario> passwordHasher)
        {
            _context = context;
            _environment = environment;
            _passwordHasher = passwordHasher;
        }


        // carregar cursos cadastrados no banco de dados para exibir no select da view
        // método privado para carregar os cursos do banco de dados e armazená-los no ViewBag
        private async Task CarregarCursos()
        {
            ViewBag.Cursos = await _context.Curso
            .OrderBy(c => c.Nome)
            .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Cadastrar()
        {
            await CarregarCursos();
            return View(new CadastrarUsuarioViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
        {
            if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
            {
                ModelState.AddModelError("TipoUsuario", "Tipo de usuário inválido.");
            }

            bool emailExists = await _context.Usuario.AnyAsync(u => u.Email == model.Email);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "O e-mail informado já está em uso.");
            }

            // Verificar campo especifico de aluno

            if (model.TipoUsuario == "Aluno")
            {
                if(string.IsNullOrWhiteSpace(model.Matricula))
                {
                    ModelState.AddModelError("Matricula", "A matrícula é obrigatória para alunos.");
                }
                else
                {
                    bool matriculaExists = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);
                    if (matriculaExists)
                    {
                        ModelState.AddModelError("Matricula", "A matrícula informada já está em uso.");
                    }
                }

                if (!model.DataNascimento.HasValue)
                {
                   ModelState.AddModelError("DataNascimento", "A data de nascimento é obrigatória para alunos.");
                }
                else if (model.DataNascimento.Value > DateOnly.FromDateTime(DateTime.Now))
                {
                    ModelState.AddModelError("DataNascimento", "A data de nascimento não pode ser futura.");
                }

                bool cursoExists = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);
                if (!cursoExists)
                {
                    ModelState.AddModelError("IdCurso", "O curso selecionado não existe.");
                }
            }

            if (!ModelState.IsValid)
            {
                await CarregarCursos();
                return View(model);
            }

            // Processar o cadastro do usuário
            return RedirectToAction("Index");
        }
    }
}