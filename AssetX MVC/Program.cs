using AssetX_MVC.Data;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllersWithViews();

            builder.Services.AddDbContext<AssetXDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("AssetX")));

            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Account/SignIn";
                    options.LogoutPath = "/Account/SignOut";
                    options.AccessDeniedPath = "/Account/SignIn";
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;
                    options.Events.OnRedirectToLogin = context =>
                    {
                        var adminPath = context.Request.Path.StartsWithSegments("/Admin");
                        context.Response.Redirect(adminPath
                            ? "/Admin/Account/SignIn?returnUrl=" + Uri.EscapeDataString(context.Request.Path + context.Request.QueryString)
                            : context.RedirectUri);
                        return Task.CompletedTask;
                    };
                    options.Events.OnRedirectToAccessDenied = options.Events.OnRedirectToLogin;
                });

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<CurrentCompany>();
            builder.Services.AddScoped<NotificationService>();
            builder.Services.AddScoped<PhotoStorage>();
            builder.Services.AddScoped<AuctionService>();
            builder.Services.AddHostedService<AuctionCloser>();
            builder.Services.AddScoped<RfqService>();
            builder.Services.AddScoped<AdminAudit>();
            builder.Services.AddHostedService<RfqCloser>();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AssetXDbContext>();
                db.Database.Migrate();
                SeedData.Run(db);
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
