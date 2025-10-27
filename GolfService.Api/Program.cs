using GolfService.Api.Configurations;
using Serilog;
using Microsoft.EntityFrameworkCore;
using GolfService.Infrastructure.Data;
using GolfService.Infrastructure;
using GolfService.Application;
using GolfService.Api.Configurations.DependencyInjection;
using GolfService.Infrastructure.Notifications;
using GolfService.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;


// 1️. Đăng ký CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .AllowAnyOrigin()       // Cho phép tất cả domain (hoặc dùng WithOrigins(...) để giới hạn)
            .AllowAnyHeader()       // Cho phép tất cả header
            .AllowAnyMethod();      // Cho phép GET, POST, PUT, DELETE, v.v.
    });
});

// **1. Đăng ký Database**
builder.Services.AddDbContext<ApplicationDbContext>(op =>
    op.UseMySql(
        config.GetConnectionString("DatabaseConnectionStringMysql"),
        new MySqlServerVersion(new Version(8, 0, 0))
    ));

// **2. Đăng ký các dịch vụ ứng dụng**
builder.Services.AddApplication(config);
builder.Services.AddInfrastructure(config);
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();
builder.Services.AddMemberGolfProfilesFeature();
builder.Services.AddNotificationServices();
builder.Services.AddScoped<IDeviceService, DeviceService>();
Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
// **4. Đăng ký Serilog**
AddSerilog(config, builder.Services);

// **3. Đăng ký MassTransit với RabbitMQ và queue 'nexcrm_queue'**
builder.Services.AddMassTransitConfig(config);

// **5. Đăng ký Swagger**
builder.Services.AddSwaggerModule();

var app = builder.Build();

// **6. Cấu hình database**
app.UseApplicationDatabase<ApplicationDbContext>(app.Services, app.Environment);

// **7. Cấu hình Middleware**
if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles();
app.MapControllers();
app.Run();

#region startup configuration

static void AddSerilog(IConfiguration configuration, IServiceCollection services)
{
    Log.Logger = new LoggerConfiguration()
        .Enrich.FromLogContext()
        .ReadFrom.Configuration(configuration)
        .CreateLogger();

    services.AddLogging(loggingBuilder =>
        loggingBuilder.AddSerilog(dispose: true));
}

#endregion
