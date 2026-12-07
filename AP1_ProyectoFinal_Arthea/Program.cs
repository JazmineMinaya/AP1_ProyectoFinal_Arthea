using AP1_ProyectoFinal_Arthea.Components;
using AP1_ProyectoFinal_Arthea.Context;
using AP1_ProyectoFinal_Arthea.Models;
using AP1_ProyectoFinal_Arthea.Services;
using AP1_ProyectoFinal_Arthea.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using ApexCharts;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var ConStr = builder.Configuration.GetConnectionString("SqlConStr");

builder.Services.AddDbContextFactory<Contexto>(o => o.UseSqlServer(ConStr, sql => sql.MigrationsAssembly("AP1_ProyectoFinal_Arthea.Data")));
builder.Services.AddScoped<Contexto>(sp => sp.GetRequiredService<IDbContextFactory<Contexto>>().CreateDbContext());

// Servicios
builder.Services.AddScoped<AdministradoresService>();
builder.Services.AddScoped<ArtistasService>();
builder.Services.AddScoped<ServiciosService>();
builder.Services.AddScoped<ClientesService>();
builder.Services.AddScoped<ObrasService>();
builder.Services.AddScoped<PedidosService>();
builder.Services.AddScoped<PortafoliosService>();
builder.Services.AddHttpClient<ModeracionImagenService>();
builder.Services.AddScoped<CarritoService>();
builder.Services.AddScoped<RegistroService>();
builder.Services.AddScoped<HistorialService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CalificacionesService>();
builder.Services.AddScoped<ReembolsosService>();
builder.Services.AddScoped<MovimientosArtistasService>();

// Identity
builder.Services.AddIdentity<Usuarios, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<Contexto>()
.AddDefaultTokenProviders();

// Autenticación de notificaciones
builder.Services.AddDataProtection();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, NotificacionesAuthenticationHandler>("Notificaciones", options => { });

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddBlazorBootstrap();
builder.Services.AddApexCharts();

// SignalR y notificaciones
builder.Services.AddSignalR();
builder.Services.AddScoped<NotificacionesService>();
builder.Services.AddScoped<INotificacionesTiempoReal, NotificacionesTiempoReal>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.UseStaticFiles();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// Inicio de sesión
app.MapPost("/auth/login", async (HttpContext http, UserManager<Usuarios> userManager, SignInManager<Usuarios> signInManager) =>
{
    var formulario = await http.Request.ReadFormAsync();
    var correo = formulario["Correo"].ToString().Trim();
    var password = formulario["Password"].ToString();

    if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
        return Results.LocalRedirect("/login?error=campos");

    var usuario = await userManager.FindByEmailAsync(correo);

    if (usuario == null || !usuario.Estado)
        return Results.LocalRedirect("/login?error=credenciales");

    var resultado = await signInManager.PasswordSignInAsync(usuario, password, isPersistent: false, lockoutOnFailure: true);

    if (!resultado.Succeeded)
        return Results.LocalRedirect(resultado.IsLockedOut ? "/login?error=bloqueado" : "/login?error=credenciales");

    return Results.LocalRedirect("/inicio");
});

// Cierre de sesión
app.MapPost("/CerrarSesion", async (SignInManager<Usuarios> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.LocalRedirect("/login");
}).RequireAuthorization();

// Acceso como visitante
app.MapPost("/auth/visitante", async (SignInManager<Usuarios> signInManager, HttpContext httpContext, Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery) =>
{
    await antiforgery.ValidateRequestAsync(httpContext);
    await signInManager.SignOutAsync();
    return Results.Redirect("/inicio");
}).AllowAnonymous();

// Hub de notificaciones
app.MapHub<NotificacionesHub>("/notificacionesHub");

// Notificaciones automáticas de llegada
Task? tareaNotificaciones = null;

app.Lifetime.ApplicationStarted.Register(() =>
{
    tareaNotificaciones = ProcesarNotificacionesLlegada(app.Services, app.Lifetime.ApplicationStopping);
});

try
{
    await app.RunAsync();
}
finally
{
    if (tareaNotificaciones != null)
        await tareaNotificaciones;
}

static async Task ProcesarNotificacionesLlegada(IServiceProvider servicios, CancellationToken cancellationToken)
{
    using var temporizador = new PeriodicTimer(TimeSpan.FromMinutes(1));

    try
    {
        do
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                using var scope = servicios.CreateScope();

                var notificacionesService = scope.ServiceProvider.GetRequiredService<NotificacionesService>();

                await notificacionesService.EnviarNotificacionesLlegada();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al procesar las notificaciones de llegada: {ex.Message}");
            }

        } while (await temporizador.WaitForNextTickAsync(cancellationToken));
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
    }
}
