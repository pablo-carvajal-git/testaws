
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Data.Entity.SqlServer;
using Newtonsoft.Json;

namespace Bookstore.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add connection strings from Web.config
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // Add services to the container
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });
            builder.Services.AddRazorPages();

            // Add Entity Framework configuration
            // Note: Using EntityFramework 6 (not EF Core) as per requirements
            // Connection string from Web.config
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

            // Add app settings from Web.config
            builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

            // Add logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Add NLog if it was used in the original application
            // builder.Logging.AddNLog();

            // Add session if needed
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(20);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Configure error handling
            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
                    var exception = exceptionHandlerPathFeature?.Error;

                    logger.LogError(exception, "An unhandled exception occurred");

                    context.Response.StatusCode = 500;
                    await context.Response.WriteAsync("An error occurred. Please try again later.");
                });
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseSession();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.MapRazorPages();

            app.Run();
        }
    }

    // Class to hold app settings from Web.config
    public class AppSettings
    {
        public string Environment { get; set; } = "Development";
        public string ServicesAuthentication { get; set; } = "local";
        public string ServicesDatabase { get; set; } = "local";
        public string ServicesFileService { get; set; } = "local";
        public string ServicesImageValidationService { get; set; } = "local";
        public string ServicesLoggingService { get; set; } = "local";
        public string AuthenticationCognitoLocalClientId { get; set; }
        public string AuthenticationCognitoAppRunnerClientId { get; set; }
        public string AuthenticationCognitoMetadataAddress { get; set; }
        public string AuthenticationCognitoCognitoDomain { get; set; }
        public string FilesBucketName { get; set; }
        public string FilesCloudFrontDomain { get; set; }
        public bool ClientValidationEnabled { get; set; } = true;
    }
}
