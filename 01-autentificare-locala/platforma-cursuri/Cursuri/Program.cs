using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Cursuri.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<ICourseCatalog, InMemoryCourseCatalog>();
builder.Services.AddSingleton<IPlatformRegistry, InMemoryPlatformRegistry>();
builder.Services.AddSingleton<ISecretariatRegistry, InMemorySecretariatRegistry>();
builder.Services.AddSingleton<LoginActivity>();

// Identitatea vine de la Keycloak (realm-ul "universitate", clientul "cursuri"). Platforma nu mai vede parole:
// trimite browserul la Keycloak (authorization code + PKCE), primește înapoi un ID token și își ține sesiunea
// într-un cookie propriu.
var keycloak = builder.Configuration.GetSection("Keycloak");
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        // Alt nume decât .AspNetCore.Cookies: un cookie rămas de la versiunea cu parole nu mai este acceptat.
        options.Cookie.Name = "cursuri.session";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
        // Un utilizator autentificat, dar fără rolul cerut, primește "forbid", nu "challenge": pagina rămâne aceeași.
        options.AccessDeniedPath = "/Account/AccessDenied";
    })
    .AddOpenIdConnect(options =>
    {
        options.Authority = keycloak["Authority"];
        options.ClientId = keycloak["ClientId"];
        // Secretul NU este în appsettings.json: vine din user-secrets (Keycloak:ClientSecret).
        options.ClientSecret = keycloak["ClientSecret"];
        // În laborator Keycloak rulează pe HTTP (start-dev); în afara mediului Development cerem HTTPS.
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();

        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.SaveTokens = true;               // id_token-ul trebuie păstrat pentru logout (id_token_hint)
        options.MapInboundClaims = false;        // păstrăm numele claim-urilor din token: sub, roles, student_id
        options.GetClaimsFromUserInfoEndpoint = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.TokenValidationParameters.NameClaimType = "preferred_username";
        options.TokenValidationParameters.RoleClaimType = "roles";

        options.Events.OnTokenValidated = context =>
        {
            var token = context.Principal!;
            var platform = context.HttpContext.RequestServices.GetRequiredService<IPlatformRegistry>();

            // Potrivirea cu contul platformei: studenții după matricol (student_id, scris în Keycloak de
            // Secretariat), personalul după numele de utilizator. preferred_username nu este garantat stabil
            // (poate fi schimbat în Keycloak); o platformă reală ar păstra în cont "sub"-ul, după prima potrivire.
            var studentId = token.FindFirst("student_id")?.Value;
            var account = studentId is not null
                ? platform.FindByMatricol(studentId)
                : platform.FindByUsername(token.FindFirst("preferred_username")?.Value ?? "");

            if (account is null)
            {
                // Decizie: cine are cont în Keycloak, dar nu are cont pe platformă (de exemplu Ioana Stan, S2026003,
                // înmatriculată la Secretariat) NU primește automat un cont. Platforma nu mai creează conturi
                // (am scos Register), iar crearea unui cont este o decizie administrativă. Nu folosim
                // context.Fail(), care ar arăta o pagină de eroare generică, ci o pagină care explică situația.
                // Sesiunea din Keycloak rămâne deschisă: pagina oferă și ieșirea din Keycloak.
                // (Elena Dumitru are cont pe platformă, dar nu există în Keycloak: nu ajunge niciodată aici,
                // pentru că nu trece de formularul Keycloak.)
                context.HandleResponse();
                context.Response.Redirect("/Account/NoAccount");
                return Task.CompletedTask;
            }

            // Sesiunea este a contului de pe platformă; rolurile și sub-ul rămân cu issuer-ul lor, Keycloak.
            context.Principal = UserPrincipal.Create(account, token);

            context.HttpContext.RequestServices.GetRequiredService<LoginActivity>()
                .Record(context.Principal);
            return Task.CompletedTask;
        };
    });

var app = builder.Build();

// Log-ul cererilor: vede fiecare cerere la intrare și răspunsul ei la ieșire.
app.Use(async (context, next) =>
{
    var watch = System.Diagnostics.Stopwatch.StartNew();
    await next(context);
    Console.WriteLine(
        $"{context.Request.Method} {context.Request.Path} -> {context.Response.StatusCode} ({watch.ElapsedMilliseconds} ms)");
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
