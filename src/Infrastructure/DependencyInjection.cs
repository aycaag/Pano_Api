using Domain.Interfaces.Repositories;
using Infrastructure.Initialization;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Services;
using System.Text;
using Infrastructure.Services.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IHostApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        var connectionString = ConnectionStringResolver.GetActiveConnectionString(configuration);

        // Interceptors
        builder.Services.AddScoped<ISaveChangesInterceptor, AuditableEntitySaveChangesInterceptor>();
        builder.Services.AddScoped<ISaveChangesInterceptor, DispatchDomainEventsInterceptor>();
        builder.Services.AddScoped<ISaveChangesInterceptor, SoftDeleteInterceptor>();
        builder.Services.AddScoped<ISaveChangesInterceptor, AuditLogInterceptor>();

        // DbContext
        builder.Services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.CommandTimeout(1800); //30dk
                    npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery); // Query execution stratejisini değiştirir, performans için eklenmiştir, risk yok, production güvenliği artar
                }
            );
        });


        #region Authentication (JWT Bearer)

        // Web ve mobil her istekte "Authorization: Bearer <access token>" gönderir.
        // Refresh token taşıması (web: HttpOnly cookie, mobil: gövde) AuthController'dadır.
        builder.Services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(s => Encoding.UTF8.GetByteCount(s.SigningKey) >= JwtSettings.MinSigningKeyBytes,
                $"Jwt:SigningKey en az {JwtSettings.MinSigningKeyBytes} byte olmalıdır.")
            .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer) && !string.IsNullOrWhiteSpace(s.Audience),
                "Jwt:Issuer ve Jwt:Audience zorunludur.")
            .Validate(s => s.AccessTokenMinutes > 0 && s.RefreshTokenDays > 0 && s.RefreshTokenReuseGraceSeconds >= 0,
                "Jwt süre ayarları geçersiz.")
            .ValidateOnStart();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                options.MapInboundClaims = true; // sub/email/role → ClaimTypes.* (ICurrentUserService bunları okur)
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = TokenService.CreateSigningKey(jwt.SigningKey),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        #endregion

        builder.Services.AddAuthorizationBuilder();

        // Identity
        builder.Services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        // Yetkiler
        builder.Services.AddAuthorization(options =>
        {
            // Örnek policy: Administrator rolündeki kullanıcılar örnek kayıt oluşturabilir (CreateSampleEntityCommand).
            options.AddPolicy(Policies.CanCreateSampleEntity, policy => policy.RequireRole(Roles.Administrator));
        });

        // IOptions Models
        builder.Services.Configure<FileStorageOptions>(configuration.GetSection("FileStorage"));
        builder.Services.Configure<SmtpSettings>(configuration.GetSection("SmtpSettings"));

        

        #region Services & Factories Registrations

        // Factories
        builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, AppUserClaimsPrincipalFactory>();

        // Services
        builder.Services.AddScoped<IRequestCancellationClassifier, RequestCancellationClassifier>();
        builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
        builder.Services.AddSingleton<ITokenService, TokenService>();
        builder.Services.AddScoped<IIdentityService, IdentityService>();
        builder.Services.AddScoped<IDbInitializer, DbInitializer>();
        builder.Services.AddScoped<ICsvFileBuilderService, CsvFileBuilderService>();
        builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
        builder.Services.AddScoped<ISmtpEmailService, SmtpEmailService>();
        builder.Services.AddScoped<IAuditLogWriter, AuditLogWriter>();

        #endregion

        #region Repository Registrations
        
        builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        builder.Services.AddScoped<ISampleEntityRepository, SampleEntityRepository>();
        builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        builder.Services.AddScoped(typeof(IRepository<,>), typeof(EfRepository<,>));

        #endregion

        // TimeProvider
        builder.Services.AddSingleton(TimeProvider.System);


        return builder.Services;
    }
}