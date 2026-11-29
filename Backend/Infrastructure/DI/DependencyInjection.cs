using Infrastructure.Mapping;
using Infrastructure.PaymentGateway;
using Infrastructure.Storage;
using Microsoft.Extensions.Logging;
using MapsterMapper;
using Domain.Entities;
using Domain.Pagination;
using Infrastructure.BackgroundTasks;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.BlockedTimes.Repositories;
using Infrastructure.BlockedTimes.Services;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Bookings.Repositories;
using Infrastructure.Bookings.Services;
using Infrastructure.ComputerClubs.Interfaces;
using Infrastructure.ComputerClubs.Services;
using Infrastructure.Data;
using Infrastructure.Favorites.Interfaces;
using Infrastructure.Favorites.Repositories;
using Infrastructure.Favorites.Services;
using Infrastructure.MatchRequests.Interfaces;
using Infrastructure.MatchRequests.Repositories;
using Infrastructure.MatchRequests.Services;
using Infrastructure.Matches.Interfaces;
using Infrastructure.Matches.Repositories;
using Infrastructure.Matches.Services;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.Notifications.Repositories;
using Infrastructure.Notifications.Services;
using Infrastructure.MeetingChats.Interfaces;
using Infrastructure.MeetingChats.Repositories;
using Infrastructure.MeetingChats.Services;
using Infrastructure.MeetingStreams.Interfaces;
using Infrastructure.MeetingStreams.Services;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.PlayerRatings.Repositories;
using Infrastructure.PlayerRatings.Services;
using Infrastructure.Payments.Interfaces;
using Infrastructure.Payments.Repositories;
using Infrastructure.Payments.Services;
using Infrastructure.Players.Interfaces;
using Infrastructure.Players.Services;
using Infrastructure.Reports.Interfaces;
using Infrastructure.Reports.Repositories;
using Infrastructure.Reports.Services;
using Infrastructure.Reviews.Interfaces;
using Infrastructure.Reviews.Repositories;
using Infrastructure.Reviews.Services;
using Infrastructure.Services.Auth.AuthInterface;
using Infrastructure.Services.Auth.AuthService;
using Infrastructure.Services.Email.EmailInterface;
using Infrastructure.Services.Email.EmailService;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.SportTypes.Interfaces;
using Infrastructure.SportTypes.Repositories;
using Infrastructure.SportTypes.Services;
using Infrastructure.StadiumAmenities.Interfaces;
using Infrastructure.StadiumAmenities.Repositories;
using Infrastructure.StadiumAmenities.Services;
using Infrastructure.StadiumPhotos.Interfaces;
using Infrastructure.StadiumPhotos.Repositories;
using Infrastructure.StadiumPhotos.Services;
using Infrastructure.StadiumSchedules.Interfaces;
using Infrastructure.StadiumSchedules.Repositories;
using Infrastructure.StadiumSchedules.Services;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Stadiums.Repositories;
using Infrastructure.Stadiums.Services;
using Infrastructure.Statistics.Interfaces;
using Infrastructure.Statistics.Repositories;
using Infrastructure.Statistics.Services;
using Infrastructure.SupportedGames.Interfaces;
using Infrastructure.SupportedGames.Repositories;
using Infrastructure.SupportedGames.Services;
using Infrastructure.SystemLogs.Interfaces;
using Infrastructure.SystemLogs.Repositories;
using Infrastructure.SystemLogs.Services;
using Infrastructure.Tournaments.Interfaces;
using Infrastructure.Tournaments.Repositories;
using Infrastructure.Tournaments.Services;
using Infrastructure.Users.Interfaces;
using Infrastructure.Users.Repositories;
using Infrastructure.Users.Services;
using Infrastructure.Workstations.Interfaces;
using Infrastructure.Workstations.Repositories;
using Infrastructure.Workstations.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StackExchange.Redis;

namespace Infrastructure.DI;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ===== DATABASE =====
        services.AddDbContext<DataContext>(options =>
            // SplitQuery по умолчанию: несколько Include коллекций одним SQL дают декартово произведение строк
            // (предупреждение EF 20504). Репозитории и так почти везде вызывали AsSplitQuery() вручную.
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        // ===== AUTOMAPPER =====
        // Mapster: конфигурация компилируется при старте — ошибка в правилах маппинга видна сразу
        var mappingConfig = MappingConfig.CreateConfig();
        mappingConfig.Compile();
        services.AddSingleton(mappingConfig);
        services.AddSingleton<IMapper>(new Mapper(mappingConfig));

        // ===== REDIS =====
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            var configOptions = ConfigurationOptions.Parse(redisConnection);
            configOptions.AbortOnConnectFail = false; // не падаем если Redis недоступен
            configOptions.ConnectTimeout = 3000;
            configOptions.SyncTimeout = 3000;
            return ConnectionMultiplexer.Connect(configOptions);
        });
        services.AddScoped<IRedisCacheService, RedisCacheService>();

        // ===== PAGINATION =====
        services.AddScoped<Pagination<Stadium>>();
        services.AddScoped<Pagination<StadiumPhoto>>();
        services.AddScoped<Pagination<Booking>>();
        services.AddScoped<Pagination<Payment>>();
        services.AddScoped<Pagination<Review>>();
        services.AddScoped<Pagination<ApplicationUser>>();
        services.AddScoped<Pagination<Match>>();
        services.AddScoped<Pagination<MatchRequest>>();
        services.AddScoped<Pagination<Notification>>();
        services.AddScoped<Pagination<Report>>();
        services.AddScoped<Pagination<SystemLog>>();

        // ===== REPOSITORIES =====
        services.AddScoped<IStadiumRepository, StadiumRepository>();
        services.AddScoped<IStadiumPhotoRepository, StadiumPhotoRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IMatchRepository, MatchRepository>();
        services.AddScoped<IMatchRequestRepository, MatchRequestRepository>();
        services.AddScoped<ISportTypeRepository, SportTypeRepository>();
        services.AddScoped<IStadiumScheduleRepository, StadiumScheduleRepository>();
        services.AddScoped<IStadiumAmenityRepository, StadiumAmenityRepository>();
        services.AddScoped<IBlockedTimeRepository, BlockedTimeRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<ISystemLogRepository, SystemLogRepository>();
        services.AddScoped<IStatisticsRepository, StatisticsRepository>();
        services.AddScoped<IWorkstationRepository, WorkstationRepository>();
        services.AddScoped<ISupportedGameRepository, SupportedGameRepository>();
        services.AddScoped<ITournamentRepository, TournamentRepository>();
        services.AddScoped<IPlayerRatingRepository, PlayerRatingRepository>();
        services.AddScoped<IMeetingChatRepository, MeetingChatRepository>();

        // ===== SERVICES =====
        services.AddScoped<IStadiumService, StadiumService>();
        services.AddScoped<IStadiumPhotoService, StadiumPhotoService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<Infrastructure.Helpers.IVenueBookingLock, Infrastructure.Helpers.PostgresVenueBookingLock>();
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<IMatchRequestService, MatchRequestService>();
        services.AddScoped<ISportTypeService, SportTypeService>();
        services.AddScoped<IStadiumScheduleService, StadiumScheduleService>();
        services.AddScoped<IStadiumAmenityService, StadiumAmenityService>();
        services.AddScoped<IBlockedTimeService, BlockedTimeService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<ISystemLogService, SystemLogService>();
        services.AddScoped<IStatisticsService, StatisticsService>();
        services.AddScoped<IComputerClubService, ComputerClubService>();
        services.AddScoped<IWorkstationService, WorkstationService>();
        services.AddScoped<ISupportedGameService, SupportedGameService>();
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IPlayerRatingService, PlayerRatingService>();
        services.AddScoped<IMeetingChatService, MeetingChatService>();
        // Webapi заменяет на SignalR-реализацию; без неё рассылка просто не выполняется
        services.TryAddSingleton<IMeetingChatNotifier, NullMeetingChatNotifier>();
        services.AddScoped<IMeetingStreamService, MeetingStreamService>();

        // ===== PAYMENT GATEWAY =====
        // Payments:Provider = Sandbox (по умолчанию, только для разработки) | Stripe
        var paymentProvider = configuration["Payments:Provider"] ?? "Sandbox";
        if (paymentProvider.Equals("Stripe", StringComparison.OrdinalIgnoreCase))
        {
            var stripe = configuration.GetSection("Payments:Stripe").Get<StripeOptions>()
                         ?? throw new InvalidOperationException("Payments:Stripe section is required when Payments:Provider = Stripe.");
            var missing = new[]
                {
                    ("SecretKey", stripe.SecretKey), ("WebhookSecret", stripe.WebhookSecret),
                    ("SuccessUrl", stripe.SuccessUrl), ("CancelUrl", stripe.CancelUrl)
                }
                .Where(x => string.IsNullOrWhiteSpace(x.Item2)).Select(x => "Payments:Stripe:" + x.Item1).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"Missing configuration: {string.Join(", ", missing)}.");

            services.AddSingleton(stripe);
            services.AddSingleton<IPaymentGateway, StripePaymentGateway>();
        }
        else if (paymentProvider.Equals("Sandbox", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IPaymentGateway, SandboxPaymentGateway>();
        }
        else
        {
            throw new InvalidOperationException($"Unknown payment provider '{paymentProvider}'. Supported: Sandbox, Stripe.");
        }

        // ===== FILE STORAGE =====
        // Локальная папка wwwroot (раздаётся как статика). Для облака — своя реализация IFileStorage.
        // Storage:Provider = Local (по умолчанию) | S3
        var storageProvider = configuration["Storage:Provider"] ?? "Local";
        if (storageProvider.Equals("S3", StringComparison.OrdinalIgnoreCase))
        {
            var s3Options = configuration.GetSection("Storage:S3").Get<S3StorageOptions>()
                            ?? throw new InvalidOperationException("Storage:S3 section is required when Storage:Provider = S3.");
            if (string.IsNullOrWhiteSpace(s3Options.Bucket) || string.IsNullOrWhiteSpace(s3Options.PublicBaseUrl))
                throw new InvalidOperationException("Storage:S3:Bucket and Storage:S3:PublicBaseUrl are required.");

            services.AddSingleton(s3Options);
            services.AddSingleton<Amazon.S3.IAmazonS3>(_ =>
            {
                var config = new Amazon.S3.AmazonS3Config { ForcePathStyle = s3Options.ForcePathStyle };
                if (!string.IsNullOrWhiteSpace(s3Options.ServiceUrl))
                    config.ServiceURL = s3Options.ServiceUrl;
                else if (!string.IsNullOrWhiteSpace(s3Options.Region))
                    config.RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(s3Options.Region);

                // без ключей SDK берёт учётные данные из окружения (IAM-роль, AWS_ACCESS_KEY_ID и т.д.)
                return string.IsNullOrWhiteSpace(s3Options.AccessKey)
                    ? new Amazon.S3.AmazonS3Client(config)
                    : new Amazon.S3.AmazonS3Client(s3Options.AccessKey, s3Options.SecretKey, config);
            });
            services.AddSingleton<IFileStorage, S3FileStorage>();
        }
        else if (storageProvider.Equals("Local", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IFileStorage>(sp => new LocalFileStorage(
                configuration["Storage:LocalRoot"] ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
                sp.GetRequiredService<ILogger<LocalFileStorage>>()));
        }
        else
        {
            throw new InvalidOperationException($"Unknown storage provider '{storageProvider}'. Supported: Local, S3.");
        }

        // ===== AUTH & EMAIL =====
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailService, EmailService>();

        // ===== BACKGROUND TASKS =====
        services.AddHostedService<BookingReminderTask>();
        services.AddHostedService<AutoCancelUnpaidBookingsTask>();
        services.AddHostedService<CompletedBookingsUpdateTask>();

        return services;
    }
}