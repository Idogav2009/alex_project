using LegoClassLibrary.ORM.DataAccess;
using Microsoft.AspNetCore.Authentication.Cookies;

// Access works only on Windows
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace alex_project
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database file location (TestApp sends its own path)
            OledbContext.SetDatabasePath(builder.Configuration["DatabasePath"] ?? Path.GetFullPath(Path.Combine(
                builder.Environment.ContentRootPath, "..", "LegoClassLibrary", "App_Data", "ido_gav_project.accdb")));

            // Add services to the container.

            // Only fields marked [Required] must be sent
            builder.Services.AddControllers(options =>
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

            // After login the client gets a cookie with the user id and role
            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
            {
                // Return an error code, not a login page
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
