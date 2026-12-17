using AirPlay;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;
bool dev = builder.Environment.IsDevelopment() && cfg.GetValue<bool>("Demo");
bool google = !string.IsNullOrWhiteSpace(cfg["Google:ClientId"]) && !string.IsNullOrWhiteSpace(cfg["Google:ClientSecret"]);
var services = builder.Services;
services.AddSingleton<ICourtTimes, CourtTimes>();
services.AddSingleton<IRecommendations, Recommendations>();
services.AddDbContextFactory<Store>(o => o.UseSqlServer(cfg.GetConnectionString("AirPlay") ??
    (builder.Environment.IsDevelopment() ? Design.Local : throw new InvalidOperationException("Configure ConnectionStrings__AirPlay"))));
services.AddIdentity<Player, IdentityRole>(o => o.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<Store>().AddUserValidator<UniversityAccountValidator>();
services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/login"; o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(4); o.SlidingExpiration = false;
    o.Events.OnValidatePrincipal = async c =>
    {
        var manager = c.HttpContext.RequestServices.GetRequiredService<SignInManager<Player>>();
        var user = await manager.ValidateSecurityStampAsync(c.Principal);
        if (user == null || !Rules.Allowed(user.Email, user.EmailConfirmed) || user.Suspended() || (!dev && user.UserName!.StartsWith("demo-"))
            || !long.TryParse(c.Principal?.FindFirstValue("airplay-expiry"), out var expiry)
            || expiry <= DateTime.UtcNow.Ticks || expiry > DateTime.MaxValue.Ticks) c.RejectPrincipal();
    };
});
if (google) services.AddAuthentication().AddGoogle(o =>
{
    o.ClientId = cfg["Google:ClientId"]!; o.ClientSecret = cfg["Google:ClientSecret"]!;
    o.SignInScheme = IdentityConstants.ExternalScheme;
    o.ClaimActions.MapJsonKey("verified", "verified_email");
    o.ClaimActions.MapJsonKey("verified", "email_verified");
    o.ClaimActions.MapJsonKey("hd", "hd"); o.ClaimActions.MapJsonKey("photo", "picture");
    o.Events.OnRemoteFailure = c => { c.HandleResponse(); c.Response.Redirect("/login?error=1#signin"); return Task.CompletedTask; };
});
services.AddAuthorization();
services.AddCascadingAuthenticationState();
services.AddRazorComponents().AddInteractiveServerComponents();
services.AddRateLimiter(o => o.AddFixedWindowLimiter("login", x => { x.Window = TimeSpan.FromMinutes(1); x.PermitLimit = 60; }));
services.AddHostedService<MailWorker>(); services.AddSingleton<Updates>(); services.AddHostedService<Worker>(); var app = builder.Build();
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseExceptionHandler(e => e.Run(c => c.Response.WriteAsync("AirPlay could not complete this request."))); }
app.UseHttpsRedirection();
app.Use(async (c, next) =>
{
    c.Response.Headers["X-Content-Type-Options"] = "nosniff"; c.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
    c.Response.Headers["Referrer-Policy"] = "same-origin"; await next();
});
app.MapStaticAssets(); app.UseRouting(); app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization(); app.UseAntiforgery();
app.MapGet("/health", async (Store db) => await db.Database.CanConnectAsync() ? Results.Ok() : Results.StatusCode(503));
app.MapGet("/login", (HttpContext c, Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf) =>
{
    var token = csrf.GetAndStoreTokens(c).RequestToken;
    var actions = google ? "<a class='btn' href='/google'>Continue with Google →</a>" : "<p>Google sign-in is awaiting configuration.</p>";
    if (dev) actions += "<form method='post' action='/demo' class='demo'><input type='hidden' name='__RequestVerificationToken' value='" + token + "'><small>Development access</small>" + string.Concat(new[] { "Student", "Player2", "Player3", "Admin" }.Select(n => $"<button name='name' value='{n}'>{n}</button>")) + "</form>";
    return Results.Content($"""
 <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>AirPlay | Air University sports</title><link rel="icon" href="/mark.svg"><link rel="stylesheet" href="/air.css"></head>
 <body class="home" id="home">
 <header class="top"><a class="brand" href="/" aria-label="AirPlay home">AirPlay<img width="32" height="32" alt="" src="/air-university.png"/></a><nav aria-label="Explore"><a class="selected" href="#home">Home</a><a href="#play">How it works</a><a href="#help">FAQs</a></nav>
 <a class="btn" href="#signin">Sign in <svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M4 12h16m-6-6 6 6-6 6"/></svg></a></header>
 <main>
 <div class="showcase"><div class="action-shot" aria-hidden="true"><span>AirPlay</span><img src="/save.jpg" alt="" fetchpriority="high"/></div>
 <div class="intro"><h1>Book your court.<br>Find your five.</h1><p>Reserve a court, join a match and build your futsal team at Air University.</p></div>
 <a class="feature" href="#play"><b>Campus futsal</b><span>5-a-side</span><img src="/ball.jpg" alt=""><div><strong>Indoor</strong><i><svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M4 12h16m-6-6 6 6-6 6"/></svg></i></div></a></div>
 <section class="panel access" id="signin">
 <div><h2><img width="24" height="24" src="/mark.svg" alt="">Sign in to AirPlay</h2>
 <p>Use your verified <strong>@{Rules.StudentDomain}</strong> Google account.</p>
 {(c.Request.Query.ContainsKey("error") ? "<p role='alert'>Sign-in denied. Check your university account or contact your administrator.</p>" : "")}</div>
 {actions}</section>
 <div id="play" class="intro-block"><small>AIR UNIVERSITY SPORTS</small><h2>From booking to kick-off</h2></div>
 <div class="grid steps"><article><span>01</span><h3>Choose a court</h3><p>Compare live availability by sport, venue and date. All times are in Pakistan Standard Time.</p></article>
 <article><span>02</span><h3>Set up a match</h3><p>Use a confirmed reservation to host a public game or invite your own players.</p></article>
 <article><span>03</span><h3>Build your team</h3><p>Meet players with compatible schedules and balance the two sides before kick-off.</p></article></div>
 <div id="help" class="intro-block"><h2>Common questions</h2></div>
 <details><summary>Who can register?</summary><p>Only holders of a verified Air University student Google account. Your first sign-in creates your profile.</p></details>
 <details><summary>When is my court confirmed?</summary><p>Some venues require approval. Check Bookings for the current status and Inbox for updates.</p></details>
 <details><summary>Can I play without organizing a game?</summary><p>Yes. Explore Matches to join an open game, request a place or accept an invitation in Inbox.</p></details>
 </main><footer>AirPlay · Air University <a href="#home">Back to top ↑</a></footer></body></html>
 """, "text/html; charset=utf-8");
});
if (google)
{
    app.MapGet("/google", (SignInManager<Player> manager) => Results.Challenge(manager.ConfigureExternalAuthenticationProperties("Google", "/complete"), ["Google"])).RequireRateLimiting("login");
    app.MapGet("/complete", async (SignInManager<Player> sign, Store db) =>
    {
        var info = await sign.GetExternalLoginInfoAsync();
        if (info == null || info.LoginProvider != "Google") return Denied();
        string? Claim(string name) => info.Principal.FindFirstValue(name);
        var email = Claim(ClaimTypes.Email) ?? "";
        if (!Rules.Allowed(email, string.Equals(Claim("verified"), "true", StringComparison.OrdinalIgnoreCase), Claim("hd"))) return Denied();
        var admin = cfg.GetSection("Admins").Get<string[]>()?.Contains(email, StringComparer.OrdinalIgnoreCase) == true;
        return await Login(sign, db, info, email, Claim(ClaimTypes.Name) ?? email.Split('@')[0], admin, Claim("photo") ?? "");
    });
}
if (dev) app.MapPost("/demo", async (HttpContext c, SignInManager<Player> sign, Store db, Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf) =>
{
    if (!await csrf.IsRequestValidAsync(c)) return Denied();
    string name = c.Request.Form["name"].ToString();
    if (name is not ("Student" or "Player2" or "Player3" or "Admin")) return Denied();
    return await Login(sign, db, new UserLoginInfo("Demo", name, "Demo"), Bootstrap.DemoEmail(name), name, name == "Admin", "");
}).RequireRateLimiting("login");
app.MapPost("/logout", async (HttpContext c, SignInManager<Player> sign, Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf) =>
{
    if (await csrf.IsRequestValidAsync(c)) { var current = await sign.UserManager.GetUserAsync(c.User); if (current != null) await sign.UserManager.UpdateSecurityStampAsync(current); await sign.SignOutAsync(); }
    return Results.Redirect("/login");
});
app.MapGet("/pictures/{key:guid}.png", (Guid key, IWebHostEnvironment env) => { var path = Path.Combine(env.ContentRootPath, "App_Data", key.ToString("N") + ".png"); return File.Exists(path) ? Results.File(path, "image/png") : Results.NotFound(); }).RequireAuthorization();
app.MapRazorComponents<AirPlay.Web.App>().AddInteractiveServerRenderMode().RequireAuthorization();
await Bootstrap.InitializeAsync(app.Services, dev && cfg.GetValue<bool>("SeedDemo"));
app.Run();

static IResult Denied() => Results.Redirect("/login?error=1");
static async Task<IResult> Login(SignInManager<Player> sign, Store db, UserLoginInfo info, string email, string name, bool admin, string photo)
{
    var users = sign.UserManager;
    await using var tx = await db.Gate();
    var p = await users.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
    // Upgrade only the four local test identities bound to the development provider.
    if (info.LoginProvider == "Demo" && p?.UserName == "demo-" + name && p.Email == name + "@example.invalid")
    {
        if (await users.FindByEmailAsync(email) != null) return Denied();
        p.Email = email;
        if (!(await users.UpdateAsync(p)).Succeeded) return Denied();
    }
    if (p == null)
    {
        if (await users.FindByEmailAsync(email) != null) return Denied();
        var prefix = email.Split('@')[0];
        p = new Player { Email = email, UserName = info.LoginProvider == "Demo" ? "demo-" + name : "au-" + Guid.NewGuid().ToString("N"), Name = name, Photo = photo, EmailConfirmed = true, Registration = prefix.All(char.IsDigit) ? prefix : "" };
        if (!(await users.CreateAsync(p)).Succeeded || !(await users.AddLoginAsync(p, info)).Succeeded) return Denied();
    }
    if (p.Suspended() || !Rules.Allowed(p.Email, p.EmailConfirmed) || !email.Equals(p.Email, StringComparison.OrdinalIgnoreCase)) return Denied();
    string role = admin ? "ADMIN" : await UniversityWorkflows.HasRole(db, p.Id, "SPORTS_COURT_MANAGER") ? "SPORTS_COURT_MANAGER" : "STUDENT";
    if (!await users.IsInRoleAsync(p, role))
    {
        if (!await db.Roles.AnyAsync(r => r.Name == role)) { db.Roles.Add(new IdentityRole(role) { NormalizedName = role.ToUpperInvariant() }); await db.SaveChangesAsync(); }
        if (!(await users.RemoveFromRolesAsync(p, await users.GetRolesAsync(p))).Succeeded || !(await users.AddToRoleAsync(p, role)).Succeeded) return Denied();
        await users.UpdateSecurityStampAsync(p);
        db.Audits.Add(new Audit { Actor = p, Action = "Role assigned", Target = "Player #" + p.Id, Detail = role }); await db.SaveChangesAsync();
    }
    await tx.CommitAsync(); await sign.SignInWithClaimsAsync(p, false, [new Claim("airplay-expiry", DateTime.UtcNow.AddHours(4).Ticks.ToString())]); return Results.Redirect("/");
}
