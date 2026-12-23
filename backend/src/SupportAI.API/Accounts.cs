using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.ComponentModel.DataAnnotations;

public record Login(string Email,string Password,string? Name);
public record RoleChange(string Role);
public static class Accounts
{
    public static string Id(this ClaimsPrincipal p)=>p.FindFirstValue("sub")!;
    public static void MapAccounts(this WebApplication app,SymmetricSecurityKey signing)
    {
        var auth=app.MapGroup("/api/auth").RequireRateLimiting("bounded");
        auth.MapPost("/register",async (Login input,UserManager<ApplicationUser> users,SupportDb db)=>{
            if(!Rules.Text(input.Name,70)||!Rules.Text(input.Email,200)||!new EmailAddressAttribute().IsValid(input.Email)||!Rules.Text(input.Password,128))
                return Results.BadRequest();
            await using var tx=await db.Database.BeginTransactionAsync();
            var user=new ApplicationUser{Email=input.Email,UserName=input.Email,DisplayName=input.Name!.Trim()};
            if(!(await users.CreateAsync(user,input.Password)).Succeeded||!(await users.AddToRoleAsync(user,"Customer")).Succeeded)
                return Results.Problem("Use a unique email and a strong password of at least 10 characters.",statusCode:400);
            await tx.CommitAsync();
            return Results.Ok();
        });
        auth.MapPost("/login",async (Login input,UserManager<ApplicationUser> users)=>{
            if(!Rules.Text(input.Email,200)||!Rules.Text(input.Password,128))return Results.Unauthorized();
            var u=await users.FindByEmailAsync(input.Email);
            if(u==null||await users.IsLockedOutAsync(u))return Results.Unauthorized();
            if(!await users.CheckPasswordAsync(u,input.Password)){await users.AccessFailedAsync(u);return Results.Unauthorized();}
            await users.ResetAccessFailedCountAsync(u);
            var roles=await users.GetRolesAsync(u);
            if(roles.Count!=1)return Results.Forbid();
            var jwt=new JwtSecurityToken("SupportAI","SupportAI.Web",
                [new("sub",u.Id),new("stamp",u.SecurityStamp!),new("role",roles[0])],
                expires:DateTime.UtcNow.AddMinutes(45), signingCredentials:new(signing,SecurityAlgorithms.HmacSha256));
            return Results.Ok(new {token=new JwtSecurityTokenHandler().WriteToken(jwt),u.Id,u.DisplayName,u.Email,role=roles[0]});
        });
        var admin=app.MapGroup("/api/admin").RequireAuthorization(p=>p.RequireRole("Admin"));
        admin.MapGet("/users",async (SupportDb db,CancellationToken ct)=>await (
            from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id
            select new {u.Id,u.DisplayName,u.Email,role=r.Name}).Take(200).ToListAsync(ct));
        admin.MapPut("/users/{id}/role",async(string id,RoleChange change,ClaimsPrincipal p,UserManager<ApplicationUser> users,SupportDb db)=>{
            if(id==p.Id()||change.Role is not ("Customer" or "SupportEmployee" or "Admin"))return Results.BadRequest();
            var u=await users.FindByIdAsync(id);
            if(u==null)return Results.NotFound();
            await using var tx=await db.Database.BeginTransactionAsync();
            if(!(await users.RemoveFromRolesAsync(u,await users.GetRolesAsync(u))).Succeeded ||
                !(await users.AddToRoleAsync(u,change.Role)).Succeeded || !(await users.UpdateSecurityStampAsync(u)).Succeeded)
                return Results.Conflict();
            await tx.CommitAsync();
            return Results.NoContent();
        });
        admin.MapGet("/overview",async(SupportDb db,CancellationToken ct)=>new {
            customers=await db.UserRoles.CountAsync(x=>x.RoleId==db.Roles.Where(r=>r.Name=="Customer").Select(r=>r.Id).First(),ct),
            tickets=await db.Tickets.CountAsync(ct),documents=await db.Documents.CountAsync(x=>x.Active,ct),
            calls=await db.Actions.CountAsync(x=>x.Tool=="Chat",ct),
            failures=await db.Actions.CountAsync(x=>!x.Success,ct),
            delivered=await db.Outbox.CountAsync(x=>x.State=="Delivered",ct),
            uncertain=await db.Outbox.CountAsync(x=>x.State=="Unknown",ct),
            pending=await db.Outbox.CountAsync(x=>x.State!="Delivered"&&x.State!="Unknown",ct),
            averageMs=await db.Actions.Where(x=>x.Tool=="Chat").AverageAsync(x=>(double?)x.DurationMs,ct),
            logs=await db.Actions.OrderByDescending(x=>x.Created).Take(50).ToListAsync(ct)});
    }
    public static async Task Seed(WebApplication app)
    {
        using var scope=app.Services.CreateScope();
        var sp=scope.ServiceProvider;
        var db=sp.GetRequiredService<SupportDb>();
        var roles=sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users=sp.GetRequiredService<UserManager<ApplicationUser>>();
        foreach(var role in new[]{"Admin","Customer","SupportEmployee"})
            if(!await roles.RoleExistsAsync(role)&&!(await roles.CreateAsync(new(role))).Succeeded)throw new InvalidOperationException("Role seed failed");
        foreach(var (alias,role,number) in new[]{("admin","Admin",""),("agent","SupportEmployee",""),("mira","Customer","SA-1024"),("omar","Customer","SA-2048")})
        {
            var email=alias+"@supportai.test";
            if(await users.FindByEmailAsync(email)!=null)continue;
            await using var tx=await db.Database.BeginTransactionAsync();
            var u=new ApplicationUser{UserName=email,Email=email,DisplayName=char.ToUpper(alias[0])+alias[1..]};
            if(!(await users.CreateAsync(u,app.Configuration["Demo:Password"]!)).Succeeded||!(await users.AddToRoleAsync(u,role)).Succeeded)
                throw new InvalidOperationException("Demo user setup failed");
            if(number!="")db.Orders.Add(new(){Number=number,CustomerId=u.Id,Created=DateTime.UtcNow.AddDays(-10),Expected=DateTime.UtcNow.AddDays(-4),
                Status="Shipped",Items=[new(){Product="Orbit desk lamp",Quantity=1}]});
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
    }
}
