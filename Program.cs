using DotNetEnv;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;

// Carrega as variáveis de ambiente do arquivo .env
// A ordem é importante, pois o carregamento das variáveis de ambiente deve ocorrer antes da criação do builder para que as configurações possam ser lidas corretamente.
Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ConexaoPadrao")
        )
);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie( options => 
    {
        // Pagina para qual o usuario sera direcionado caso nao esteja autenticado
        options.LoginPath = "/Login/Index";
        
        // Pagina para qual a pessoa ira ser redirecionada caso o acesso seja negado
        options.AccessDeniedPath = "/Login/AcessoNegado";

        // Define o tempo de validade da autenticação
        options.ExpireTimeSpan = TimeSpan.FromHours(2);

        // Renova a validade da autenticação conforme a atividade do usuario
        options.SlidingExpiration = true;
    });
    //Registra os recursos de autorização
    builder.Services.AddAuthorization();

    builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

var app = builder.Build();

    //  using (var scope = app.Services.CreateScope())
    //   {  var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    //   var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
       
    //    var usuarios = contexto.Usuario .Where(u => u.IdUsuario == 8) .ToList(); foreach (var usuario in usuarios) {
    //     usuario.Senha = passwordHasher.HashPassword(usuario, usuario.Senha); } 
    //  contexto.SaveChanges(); }



// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// a ordem de uso do UseAuthentication e UseAuthorization é importante, pois o UseAuthentication deve ser chamado antes do UseAuthorization para garantir que a autenticação seja processada antes da autorização.

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
