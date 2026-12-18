using Microsoft.AspNetCore.Authentication.Cookies;
using JobSiteBEAD.Models.DB;
using JobSiteBEAD.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews();


builder.Services.AddDbContext<BeadJobsDB>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))); // BeadJobsDB kontextus hozzáadása az adatbázis kapcsolat beállításával


builder.Services.AddScoped<IJobService, JobService>(); // IJobService és JobService regisztrálása a DI konténerben


builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme) // Cookie alapú autentikáció engedélyezése
    .AddCookie(options =>
    {
        options.LoginPath = "/LoginC/Login"; 
        options.AccessDeniedPath = "/LoginC/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // Engedélyezzük az autentikációt a application pipeline-ban
app.UseAuthorization(); // Engedélyezzük az autorizációt a application pipeline-ban

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=LoginC}/{action=Login}/{id?}");

app.Run();