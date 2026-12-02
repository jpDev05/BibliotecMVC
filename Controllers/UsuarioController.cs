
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
                if (string.IsNullOrWhiteSpace(model.Matricula))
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

            // Validações específicas para administradores
            if (model.TipoUsuario == "Administrador")
            {
                if (string.IsNullOrWhiteSpace(model.NIF))
                {
                    ModelState.AddModelError("NIF", "O NIF é obrigatório para administradores.");
                }
                else
                {
                    bool nifExists = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);
                    if (nifExists)
                    {
                        ModelState.AddModelError("NIF", "O NIF informado já está em uso.");
                    }
                }
            }

            // Verifica a extensão da imagem
            if (model.Foto != null)
            {
                // Obter a extensão do arquivo da foto e converte para letras minúsculas
                var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

                // Definir as extensões de arquivo permitidas
                string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

                if (!extensoesPermitidas.Contains(extensao))
                {
                    ModelState.AddModelError("Foto", "A foto deve ser um arquivo de imagem válido (jpg, jpeg, png, webp).");
                }
            }


            // Se houver erros de validação, recarregar os cursos e retornar a view com os erros
            if (!ModelState.IsValid)
            {
                await CarregarCursos();
                return View(model);
            }



            // Criar um novo usuário com os dados do modelo
            Usuario usuario = new Usuario
            {
                Nome = model.Nome,
                Email = model.Email,
                DataCadastro = DateTime.Now,
                Excluido = false
            };

            // Hash da senha antes de salvar no banco de dados
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

            if (model.Foto != null)
            {

                var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

                Directory.CreateDirectory(pasta); // Cria o diretório se não existir

                var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

                var nomeArquivo = Guid.NewGuid().ToString() + extensao;

                var caminhoArquivo = Path.Combine(pasta, nomeArquivo);

                using (var stream = new FileStream(caminhoArquivo, FileMode.Create))
                {
                    await model.Foto.CopyToAsync(stream);
                }

                usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;

                _context.Usuario.Add(usuario);
                await _context.SaveChangesAsync();

                if (model.TipoUsuario == "Aluno")
                {
                    Aluno aluno = new Aluno
                    {
                        IdAlunoNavigation = usuario,
                        Matricula = model.Matricula!,
                        Celular = model.Celular,
                        DataNascimento = model.DataNascimento!.Value,
                        IdCurso = model.IdCurso!.Value,
                        EmailVerificado = false
                    };

                    _context.Aluno.Add(aluno);
                }
                else if (model.TipoUsuario == "Administrador")
                {
                    Administrador administrador = new Administrador
                    {
                        IdAdministradorNavigation = usuario,
                        NIF = model.NIF!,
                        NivelAcesso = 1
                    };

                    _context.Administrador.Add(administrador);
                }

                // Salvar as alterações no banco de dados
                await _context.SaveChangesAsync();


                // Exibir mensagem de sucesso usando TempData
                // Podemos estilizar depois
                TempData["Sucesso"] = "Usuário cadastrado com sucesso!";
            }


            // Processar o cadastro do usuário
            return RedirectToAction("Index");
        }

        [HttpGet]

        public async Task<IActionResult> Index(string? busca, int? idCurso, string? tipoUsuario, bool excluido)
        {
            // Cria a consulta inicial para buscar os usuários no banco de dados, incluindo as informações relacionadas de Aluno e Administrador. A consulta é construída usando o Entity Framework Core, que permite realizar consultas em bancos de dados relacionais de forma mais intuitiva e orientada a objetos.
            var consulta = _context.Usuario
            .Include(u => u.Aluno)
            .ThenInclude(a => a!.IdCursoNavigation)
            .Include(u => u.Administrador)
            .AsQueryable();

            if(!string.IsNullOrWhiteSpace(busca))
            {
                consulta = consulta.Where(u => u.Nome.Contains(busca) || u.Email.Contains(busca) || (u.Aluno != null && u.Aluno.IdCursoNavigation.Nome.Contains(busca)));
            }

            if (idCurso.HasValue)
            {
                consulta = consulta.Where(u => u.Aluno != null && u.Aluno.IdCurso == idCurso.Value);
            }

            await CarregarCursos();

            ViewBag.Busca = busca;
            ViewBag.IdCurso = idCurso;
            ViewBag.TipoUsuario = tipoUsuario;
            ViewBag.Excluido = excluido;

            var usuarios = await consulta
            .OrderBy(u => u.Nome)
            .ToListAsync();

            return View(usuarios);
        }

    }
}