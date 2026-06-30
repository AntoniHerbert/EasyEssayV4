using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using EasyEssay.Application.Interfaces;
using EasyEssay.Application.Services;
using EasyEssay.Infrastructure.Data;
using EasyEssay.Infrastructure.ExternalServices;
using EasyEssay.Infrastructure.Notifications;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ====== DATABASE ======
var connStr = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=db;Database=EasyEssay_db;Username=postgres;Password=postgres";
builder.Services.AddDbContext<EasyEssayDbContext>(opt => opt.UseNpgsql(connStr));

// ====== AUTH ======
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "super_secreta_chave_de_emergencia_123!super_secreta";
var key = Encoding.UTF8.GetBytes(jwtSecret);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = false, ValidateAudience = false, ClockSkew = TimeSpan.Zero
        };
        opt.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                ctx.Token = ctx.Request.Cookies["auth_session"];
                if (string.IsNullOrEmpty(ctx.Token))
                {
                    var auth = ctx.Request.Headers.Authorization.FirstOrDefault();
                    if (auth?.StartsWith("Bearer ") == true) ctx.Token = auth[7..];
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// ====== RATE LIMITING ======
builder.Services.AddRateLimiter(opt =>
{
    opt.AddFixedWindowLimiter("api", o => { o.PermitLimit = 100; o.Window = TimeSpan.FromMinutes(1); });
    opt.AddFixedWindowLimiter("createEssay", o => { o.PermitLimit = 5; o.Window = TimeSpan.FromMinutes(15); });
    opt.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = 429;
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { message = "Too many requests." }, ct);
    };
});

// ====== CORS ======
var allowedOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS")?.Split(',')
    ?? new[] { "http://localhost:5173", "http://localhost:3000", "http://localhost:8080" };
builder.Services.AddCors(opt => opt.AddDefaultPolicy(p =>
    p.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader().AllowCredentials()));

// ====== DI ======
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<EasyEssayDbContext>());
builder.Services.AddSingleton<WebSocketService>();
builder.Services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<WebSocketService>());
builder.Services.AddScoped<IUserRepository, EasyEssay.Infrastructure.Repositories.UserRepository>();
builder.Services.AddScoped<IProfileRepository, EasyEssay.Infrastructure.Repositories.ProfileRepository>();
builder.Services.AddScoped<IFriendshipRepository, EasyEssay.Infrastructure.Repositories.FriendshipRepository>();
builder.Services.AddScoped<IMessageRepository, EasyEssay.Infrastructure.Repositories.MessageRepository>();
builder.Services.AddScoped<IEssayRepository, EasyEssay.Infrastructure.Repositories.EssayRepository>();
builder.Services.AddScoped<IReviewRepository, EasyEssay.Infrastructure.Repositories.ReviewRepository>();
builder.Services.AddScoped<IEssayLikeRepository, EasyEssay.Infrastructure.Repositories.EssayLikeRepository>();
builder.Services.AddScoped<ICommunityRepository, EasyEssay.Infrastructure.Repositories.CommunityRepository>();
builder.Services.AddScoped<IExploreRepository, EasyEssay.Infrastructure.Repositories.ExploreRepository>();
builder.Services.AddSingleton<IAiClient, GrokAiClient>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<FriendshipService>();
builder.Services.AddScoped<MessageService>();
builder.Services.AddScoped<EssayService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<EssayLikeService>();
builder.Services.AddScoped<AiService>();
builder.Services.AddScoped<CommunityService>();
builder.Services.AddScoped<ExploreService>();

builder.Services.AddControllers().AddJsonOptions(opt =>
{
    opt.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    opt.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    opt.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    opt.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.SnakeCaseLower));
});

var app = builder.Build();

// ====== MIDDLEWARE ======
app.UseCors();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();

// ====== HEALTH ======
app.MapGet("/health", async (EasyEssayDbContext db) =>
{
    try { await db.Database.CanConnectAsync(); return Results.Ok("OK"); }
    catch { return Results.StatusCode(500); }
});

// ====== WEBSOCKET ======
app.Map("/ws", async (HttpContext ctx, WebSocketService ws) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    var userId = ctx.Request.Query["userId"].FirstOrDefault();
    if (string.IsNullOrEmpty(userId)) { ctx.Response.StatusCode = 400; return; }
    var socket = await ctx.WebSockets.AcceptWebSocketAsync();
    await ws.HandleWebSocketAsync(socket, userId);
});

// ====== CONTROLLERS ======
app.MapControllers();

// ====== SPA FALLBACK ======
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

// ====== STARTUP ======
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EasyEssayDbContext>();
    await db.Database.EnsureCreatedAsync();
}

var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
app.Urls.Add($"http://0.0.0.0:{port}");
Console.WriteLine($"🚀 EasyEssay C# API running on port {port}");
app.Run();
