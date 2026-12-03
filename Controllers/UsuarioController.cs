using System.Security.Claims;
using Bibliotec_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;

namespace ProjetoBibliotecMVC.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    //permite o acesso Às informações do ambiente da aplicação, como o caminha da pasta wwwroot
    private readonly IWebHostEnvironment _environment;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(AppDbContext context, IWebHostEnvironment environment, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _passwordHasher = passwordHasher;
    }

    //carrega os cursos cadastrados no banco de dados
    //ViewBag -> uriliza tipagem dinamica, permitindo criar e acessar as prorpeidades sem precisar realizar uma conversão explícita de tipo
    private async Task CarregarCursos()
    {
        ViewBag.Cursos = await _context.Curso
        .OrderBy(c => c.Nome)
        .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        //carrega os cursos cadastrados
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

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if (emailExiste)
        {
            ModelState.AddModelError("Emai", "Este E-mail já está cadastrado.");
        }

        //valida campos específicos de aluno
        if (model.TipoUsuario == "Aluno")
        {
            //Vali da se o cmapo está vazio ou se possui espaços em branco
            if (string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Infomre a matrícula.");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);
                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Esta matricula já está cadastrada");
                }

            }

            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Informe a data de nascimento.");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida");
            }
            bool CursoExiste = await _context.Aluno.AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!CursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido");
            }
        }

        //Valida os campos específicos do administrador
        if (model.TipoUsuario == "Administrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "O NIF já está cadastrado");
                }
            }
        }

        if (model.Foto != null)
        {
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            //Verifica se a extensão do arquivo está entre as permitidas

            //Contains(extensao) -> Verifica se determinado valor está dentro do array
            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "O arquivo selecionado não é de um formato permitido. Utilize um arquivo .png, .jpg, .jpeg ou .webp");
            }
        }
        //Verifica se existem erros de validação
        if (!ModelState.IsValid)
        {
            //temos que carregar os cursos novamente
            await CarregarCursos();
            return View(model);
        }

        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false
        };

        //Gera o hash da senha
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (model.Foto != null)
        {
            //wwwroot/imgs/usuarios
            //Define a psta onde as fotos serão armazenadas
            //_environment.WebRootPath: Retorna o caminho físico da pasta wwwroot
            //Path.Combine(): combina as partes do caminho, utilizando separadores do sistema operacional ("/" no windows)
            // "imgs", "usuarios": são as subpastas onde as imagens serão armazenadas.
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

            Directory.CreateDirectory(pasta);

            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            var nomeArquivo = Guid.NewGuid().ToString() + extensao;

            //Monta o caminho completo do arquivo
            var caminho = Path.Combine(pasta, nomeArquivo);

            //Salva a imagem
            //FileStream(): classe utilizada para realizar operações de leitura e escrita em arquivos
            //FileMdoe.Create: Cria um novo arquivo ou sobreescreve um arquivo existente
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                //CopyToAsync(stream): copia o conteúdo da foto que o usuário enviou (model.Foto) enviando para o arquivo.
                await model.Foto.CopyToAsync(stream);
            }

            //Define o caminho da foto no banco de dados
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;

        }

        _context.Usuario.Add(usuario);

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
        if (model.TipoUsuario == "Administrador")
        {
            Administrador administrador = new Administrador
            {
                IdAdministradorNavigation = usuario,
                NIF = model.NIF!,
                NivelAcesso = 1
            };

            _context.Administrador.Add(administrador);
        }
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Usuário cadastrado com sucesso";

        return RedirectToAction("Index");


    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? idCurso, string? tipoUsuario, bool? excluido)
    {
        //Cria a consulta dos usuários e seus relacionamentos (JOIN)
        var consulta = _context.Usuario
            //Carrega os dados do aluno e do curso associado a ele
            //Include: carrega um relacionamento direto da entidade principal (Usuário)
            .Include(u => u.Aluno)
                //ThenInclude carrega o relacionamento direto da entidade incluida anteriormente (Aluno)
                .ThenInclude(a => a!.IdCursoNavigation)
            .Include(u => u.Administrador)
            //.AsQueryable(): permite construir a consulta antes de executá-la
            //Possibilita adicionar filtros, ordenações e outras condições antes da busca no banco de dados
            .AsQueryable();

        //Se existir algo na busca, procura por email, nome ou curso
        if (!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(u =>
            u.Nome.Contains(busca) ||
            u.Email.Contains(busca) ||
            (u.Aluno != null &&
                u.Aluno.IdCursoNavigation.Nome.Contains(busca))
            );
        }
        //Filtra pelo curso selecionado
        if (idCurso.HasValue)
        {
            consulta = consulta.Where(u =>
            u.Aluno != null &&
            u.Aluno.IdCurso == idCurso.Value
            );
        }

        //Filtra pelo tipo de usuário
        if (tipoUsuario == "Aluno")
        {
            consulta = consulta.Where(a =>
            a.Aluno != null
            );
        }
        else if (tipoUsuario == "Administrador")
        {
            consulta = consulta.Where(a =>
            a.Administrador != null
            );
        }

        //Filtra pelo status do usuário
        if (excluido.HasValue)
        {
            consulta = consulta.Where(u =>
            u.Excluido == excluido.Value);
        }

        //Carrega os cursos disponíveis para o filtro
        await CarregarCursos();

        ViewBag.Busca = busca;
        ViewBag.IdCurso = idCurso;
        ViewBag.tipoUsuario = tipoUsuario;
        ViewBag.Excluido = excluido;

        //executa a consulta e ordena os usuários pelo nome
        var usuarios = await consulta
            .OrderBy(u => u.Nome)
            .ToListAsync();

        //Retorna a visualização da index (listagem de usuários) com os usuários encontrados (com filtro ou sem)
        return View(usuarios);

    }

    [HttpPost]
    public async Task<IActionResult> Excluir(int id)
    {
        //Obtem o ID do usuário autenticado
        var idUsuarioLogado = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (idUsuarioLogado == id.ToString())
        {
            TempData["Erro"] = "Você não pode excluir sua própria conta";
            return RedirectToAction("Index");
        }

        //Busca o usuario pelo ID
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.IdUsuario == id);

        //Veriica se o usuário existe
        if (usuario == null)
        {
            return NotFound();
        }

        //Realiza a exclusão lógica do usuário
        usuario.Excluido = true;

        //Salva a alteração no banco de dados
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "usuário excluído com sucesso";

        //Redireciona para a listagem de usuários (atualizada)
        return RedirectToAction("Index");
    }
    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        //Busca o usuário e seus relacionamentos
        var usuario = await _context.Usuario
            .Include(u => u.Aluno)
            .Include(u => u.Administrador)
            .FirstOrDefaultAsync(u => u.IdUsuario == id);

        if (usuario == null)
        {
            return NotFound();
        }

        await CarregarCursos();

        var model = new EditarUsuarioViewModel
        {
            IdUsuario = usuario.IdUsuario,
            Nome = usuario.Nome,
            Email = usuario.Email,
            CaminhoFoto = usuario.CaminhoFoto,

            TipoUsuario = usuario.Administrador != null
            ? "Administrador"
            : "Aluno",

            Celular = usuario.Aluno?.Celular,
            DataNascimento = usuario.Aluno?.DataNascimento,
            Matricula = usuario.Aluno?.Matricula,
            IdCurso = usuario.Aluno?.IdCurso,
            NIF = usuario.Administrador?.NIF,
        };

        return View(model);
    }
    [HttpPost]
    public async Task<IActionResult> Editar(EditarUsuarioViewModel model)
    {
        //Busca o usuário e seus relacionamentos
        var usuario = await _context.Usuario
            .Include(u => u.Aluno)
            .Include(u => u.Administrador)
            .FirstOrDefaultAsync(u => u.IdUsuario == model.IdUsuario);

        if (usuario == null)
        {
            return NotFound();
        }

        //Obtém o tipo de usuário diretamente do banco de dados
        model.TipoUsuario = usuario.Administrador != null
            ? "Administrador"
            : "Aluno";

        //Mantém o caminho da foto atual
        model.CaminhoFoto = usuario.CaminhoFoto;


        //Verifica se o email pertence a outro usuario
        bool emailExiste = await _context.Usuario
            .AnyAsync(u =>
            u.Email == model.Email &&
            u.IdUsuario != model.IdUsuario
            );

        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Este E-mail já está cadastrado");
        }

        if (usuario.Aluno != null)
        {
            if (string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno
                    .AnyAsync(a =>
                        a.Matricula == model.Matricula &&
                        a.IdAluno != model.IdUsuario
                    );
                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Esta matrícula já está cadastrada");
                }
            }

            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida");
            }

            bool cursoExiste = await _context.Curso
                .AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido");
            }


        }

        if (usuario.Administrador != null)
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF");
            }
            else
            {
                bool nifExiste = await _context.Administrador
                    .AnyAsync(a =>
                        a.NIF == model.NIF &&
                        a.IdAdministrador != model.IdUsuario
                    );
                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado");
                }
            }
        }

                if (model.Foto != null)
        {
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            //Verifica se a extensão do arquivo está entre as permitidas

            //Contains(extensao) -> Verifica se determinado valor está dentro do array
            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "O arquivo selecionado não é de um formato permitido. Utilize um arquivo .png, .jpg, .jpeg ou .webp");
            }
        }
        //Verifica se existem erros de validação
        if (!ModelState.IsValid)
        {
            //temos que carregar os cursos novamente
            await CarregarCursos();
            return View(model);
        }


        //Atualiza os dados do usuário
        usuario.Nome = model.Nome;
        usuario.Email = model.Email;

        if (!string.IsNullOrWhiteSpace(model.Senha))
        {
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);
        }

        if(usuario.Aluno != null)
        {
            usuario.Aluno.Celular = model.Celular;
            usuario.Aluno.DataNascimento = model.DataNascimento!.Value;
            usuario.Aluno.Matricula = model.Matricula!;
            usuario.Aluno.IdCurso = model.IdCurso!.Value;
        }

        if(usuario.Administrador != null)
        {
            usuario.Administrador.NIF = model.NIF!;
        }

                if (model.Foto != null)
        {
            //wwwroot/imgs/usuarios
            //Define a psta onde as fotos serão armazenadas
            //_environment.WebRootPath: Retorna o caminho físico da pasta wwwroot
            //Path.Combine(): combina as partes do caminho, utilizando separadores do sistema operacional ("/" no windows)
            // "imgs", "usuarios": são as subpastas onde as imagens serão armazenadas.
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

            Directory.CreateDirectory(pasta);

            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            var nomeArquivo = Guid.NewGuid().ToString() + extensao;

            //Monta o caminho completo do arquivo
            var caminho = Path.Combine(pasta, nomeArquivo);

            //Salva a imagem
            //FileStream(): classe utilizada para realizar operações de leitura e escrita em arquivos
            //FileMdoe.Create: Cria um novo arquivo ou sobreescreve um arquivo existente
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                //CopyToAsync(stream): copia o conteúdo da foto que o usuário enviou (model.Foto) enviando para o arquivo.
                await model.Foto.CopyToAsync(stream);
            }

            //Define o caminho da foto no banco de dados
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;

        }

        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Usuário atualizado com sucesso";

        return RedirectToAction("Index");

    }

}