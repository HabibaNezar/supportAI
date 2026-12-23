global using Microsoft.AspNetCore.Identity;
global using Microsoft.EntityFrameworkCore;
global using SupportAI.Application;
global using SupportAI.Domain;
global using SupportAI.Infrastructure;
global using System.Security.Claims;
global using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
using System.Text;

var builder=WebApplication.CreateBuilder(args);
var services=builder.Services;
var config=builder.Configuration;
var connection=config.GetConnectionString("SupportAI") ?? throw new InvalidOperationException("Missing database");
if(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection).InitialCatalog!="SupportAI_Dev")
    throw new InvalidOperationException("Only SupportAI_Dev is supported");
services.AddDbContext<SupportDb>(o=>o.UseSqlServer(connection));
services.AddIdentityCore<ApplicationUser>(o=>{
    o.User.RequireUniqueEmail=true;
    o.Password.RequiredLength=10;
    o.Lockout.MaxFailedAccessAttempts=5;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<SupportDb>();
string Required(string key) => config[key] is {Length:>=32} v ? v : throw new InvalidOperationException("Missing or short "+key);
var signing=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Required("Jwt:Key")));
services.AddSingleton(signing);
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
    o.MapInboundClaims=false;
    o.IncludeErrorDetails=false;
    o.TokenValidationParameters=new(){
        ValidIssuer="SupportAI", ValidAudience="SupportAI.Web", IssuerSigningKey=signing,
        ValidateIssuer=true,ValidateAudience=true,ValidateLifetime=true,ValidateIssuerSigningKey=true,
        ValidAlgorithms=[SecurityAlgorithms.HmacSha256],ClockSkew=TimeSpan.FromSeconds(10),
        RoleClaimType="role",NameClaimType="sub"
    };
    o.Events=new(){ OnTokenValidated=async c=>{
        var user=await c.HttpContext.RequestServices.GetRequiredService<SupportDb>().Users.AsNoTracking()
            .SingleOrDefaultAsync(u=>u.Id==c.Principal!.FindFirstValue("sub"),c.HttpContext.RequestAborted);
        if(user==null || user.SecurityStamp!=c.Principal!.FindFirstValue("stamp")) c.Fail("Invalid session");
    }};
});
services.AddAuthorization();
services.AddProblemDetails();
services.AddOpenApi();
services.AddCors(o=>o.AddDefaultPolicy(p=>p.WithOrigins("http://localhost:4200").AllowAnyMethod().AllowAnyHeader().WithExposedHeaders("X-Correlation-ID")));
services.AddRateLimiter(o=>{
    o.RejectionStatusCode=429;
    o.AddPolicy("bounded",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.User.Identity?.Name??ctx.Connection.RemoteIpAddress?.ToString()??"local",
        _=>new FixedWindowRateLimiterOptions{PermitLimit=30,Window=TimeSpan.FromMinutes(1)}));
});
services.AddHttpClient("local").ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false});
services.AddScoped<IReadinessProbe>(sp=>new LocalProbe(sp.GetRequiredService<IHttpClientFactory>().CreateClient("local"),connection));
var key=Required("N8n:WebhookKey");
Required("Agent:ServiceKey");
services.AddHttpClient("flows",h=>{
    h.BaseAddress=new Uri("http://127.0.0.1:5678/webhook/supportai/");
    h.DefaultRequestHeaders.Add("X-SupportAI-Webhook-Key",key);
    h.Timeout=TimeSpan.FromSeconds(65);
    h.MaxResponseContentBufferSize=2_000_000;
}).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false});
services.AddScoped<IAgentService>(sp=>new WorkflowClient(sp.GetRequiredService<IHttpClientFactory>().CreateClient("flows")));
services.AddSingleton<Grants>();
services.AddHttpClient("vectors",h=>{
    h.Timeout=TimeSpan.FromSeconds(10);
    if(config["Qdrant:Key"] is {} q)h.DefaultRequestHeaders.Add("api-key",q);
}).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false});
services.AddScoped(sp=>{
    var clients=sp.GetRequiredService<IHttpClientFactory>();
    return new PolicyIndex(clients.CreateClient("flows"),clients.CreateClient("vectors"));
});
if(config.GetValue<bool>("Workers:Enabled"))services.AddHostedService<Dispatcher>();
var app=builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
if(app.Environment.IsDevelopment()) app.MapOpenApi();
app.Use(async(ctx,next)=>{
    ctx.TraceIdentifier=Guid.NewGuid().ToString();
    ctx.Response.Headers["X-Correlation-ID"]=ctx.TraceIdentifier;
    ctx.Response.Headers.CacheControl="no-store";
    await next();
    app.Logger.LogInformation("Request {Id} returned {Status}",ctx.TraceIdentifier,ctx.Response.StatusCode);
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapGet("/health/live",()=>Results.Ok(new {live=true}));
app.MapGet("/health/ready",async (IReadinessProbe probe,CancellationToken token)=>{
    var status=await probe.CheckAsync(token);
    return Results.Json(status,statusCode:status.Ready?200:503);
}).Produces<Readiness>().Produces<Readiness>(503);
app.MapAccounts(signing);
app.MapChat();
app.MapCases();
app.MapAgentTools();
app.MapKnowledge();
Dispatcher.MapCallbacks(app);
if(app.Environment.IsDevelopment() && config.GetValue<bool>("Demo:Seed")) await Accounts.Seed(app);
app.Run();
public partial class Program { }
