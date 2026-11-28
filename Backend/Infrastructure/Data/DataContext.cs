using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class DataContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    public DataContext(DbContextOptions<DataContext> options) : base(options) {}

    public DbSet<Booking> Bookings { get; set; } = null!;
    public DbSet<Match> Matches { get; set; } = null!;
    public DbSet<MatchRequest> MatchRequests { get; set; } = null!;
    public DbSet<Payment> Payments { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;
    public DbSet<Stadium> Stadiums { get; set; } = null!;
    public DbSet<StadiumPhoto> StadiumPhotos { get; set; } = null!;
    public DbSet<SportType> SportTypes { get; set; } = null!;
    public DbSet<StadiumSchedule> StadiumSchedules { get; set; } = null!;
    public DbSet<StadiumAmenity> StadiumAmenities { get; set; } = null!;
    public DbSet<BlockedTime> BlockedTimes { get; set; } = null!;
    public DbSet<Favorite> Favorites { get; set; } = null!;
    public DbSet<Notification> Notifications { get; set; } = null!;
    public DbSet<NotificationSetting> NotificationSettings { get; set; } = null!;
    public DbSet<Report> Reports { get; set; } = null!;
    public DbSet<ReviewPhoto> ReviewPhotos { get; set; } = null!;
    public DbSet<BookingPC> BookingPCs { get; set; } = null!;
    public DbSet<BookingAmenity> BookingAmenities { get; set; } = null!;
    public DbSet<ComputerClubSpec> ComputerClubSpecs { get; set; } = null!;
    public DbSet<PCWorkstation> PCWorkstations { get; set; } = null!;
    public DbSet<SupportedGame> SupportedGames { get; set; } = null!;
    public DbSet<Tournament> Tournaments { get; set; } = null!;
    public DbSet<TournamentMatch> TournamentMatches { get; set; } = null!;
    public DbSet<SystemLog> SystemLogs { get; set; } = null!;
    public DbSet<PlayerRating> PlayerRatings { get; set; } = null!;
    public DbSet<MeetingMessage> MeetingMessages { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Booking
        builder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);

            entity.HasOne(b => b.Stadium)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.StadiumId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(b => b.TotalPrice)
                .HasColumnType("decimal(18,2)");

            entity.Property(b => b.PrepaymentAmount)
                .HasColumnType("decimal(18,2)");

            entity.Property(b => b.AmenitiesPrice)
                .HasColumnType("decimal(18,2)");

            entity.Property(b => b.RefundAmount)
                .HasColumnType("decimal(18,2)");

            entity.HasIndex(b => new { b.StadiumId, b.StartTime, b.EndTime });
            entity.HasIndex(b => b.UserId);
            entity.HasIndex(b => b.Status);
        });

        // Match
        builder.Entity<Match>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.HasOne(m => m.Stadium)
                .WithMany(s => s.Matches)
                .HasForeignKey(m => m.StadiumId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(m => m.Creator)
                .WithMany(u => u.CreatedMatches)
                .HasForeignKey(m => m.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(m => m.PricePerPlayer)
                .HasColumnType("decimal(18,2)");

            entity.HasOne(m => m.Booking)
                .WithMany()
                .HasForeignKey(m => m.BookingId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(m => m.SportType)
                .WithMany()
                .HasForeignKey(m => m.SportTypeId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(m => m.Game)
                .WithMany()
                .HasForeignKey(m => m.GameId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(m => new { m.IsPublic, m.Status });
        });

        // MatchRequest
        builder.Entity<MatchRequest>(entity =>
        {
            entity.HasKey(mr => mr.Id);

            entity.HasOne(mr => mr.Match)
                .WithMany(m => m.Requests)
                .HasForeignKey(mr => mr.MatchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(mr => mr.User)
                .WithMany(u => u.MatchRequests)
                .HasForeignKey(mr => mr.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Payment
        builder.Entity<Payment>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.HasOne(p => p.Booking)
                .WithOne(b => b.Payment)
                .HasForeignKey<Payment>(p => p.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.User)
                .WithMany(u => u.Payments)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(p => p.Amount)
                .HasColumnType("decimal(18,2)");
        });

        // Review
        builder.Entity<Review>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.HasOne(r => r.Stadium)
                .WithMany(s => s.Reviews)
                .HasForeignKey(r => r.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.User)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(r => r.Rating)
                .HasColumnType("int")
                .HasAnnotation("Range", new[] { 1, 5 });
        });

        // Stadium
        builder.Entity<Stadium>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.HasOne(s => s.Owner)
                .WithMany(u => u.OwnedStadiums)
                .HasForeignKey(s => s.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(s => s.PricePerHour)
                .HasColumnType("decimal(18,2)");

            entity.Property(s => s.FullVenuePricePerHour)
                .HasColumnType("decimal(18,2)");

            entity.HasOne(s => s.SportType)
                .WithMany(st => st.Stadiums)
                .HasForeignKey(s => s.SportTypeId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(s => new { s.IsActive, s.IsApproved });
            entity.HasIndex(s => s.VenueType);
            entity.HasIndex(s => s.OwnerId);
        });

        // StadiumPhoto
        builder.Entity<StadiumPhoto>(entity =>
        {
            entity.HasKey(sp => sp.Id);

            entity.HasOne(sp => sp.Stadium)
                .WithMany(s => s.Photos)
                .HasForeignKey(sp => sp.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SportType
        builder.Entity<SportType>(entity =>
        {
            entity.HasKey(st => st.Id);
            entity.HasIndex(st => st.Name).IsUnique();
        });

        // StadiumSchedule
        builder.Entity<StadiumSchedule>(entity =>
        {
            entity.HasKey(ss => ss.Id);

            entity.HasOne(ss => ss.Stadium)
                .WithMany(s => s.Schedules)
                .HasForeignKey(ss => ss.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(ss => new { ss.StadiumId, ss.DayOfWeek });
        });

        // StadiumAmenity
        builder.Entity<StadiumAmenity>(entity =>
        {
            entity.HasKey(sa => sa.Id);

            entity.HasOne(sa => sa.Stadium)
                .WithMany(s => s.Amenities)
                .HasForeignKey(sa => sa.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(sa => sa.AdditionalPrice)
                .HasColumnType("decimal(18,2)");
        });

        // BlockedTime
        builder.Entity<BlockedTime>(entity =>
        {
            entity.HasKey(bt => bt.Id);

            entity.HasOne(bt => bt.Stadium)
                .WithMany(s => s.BlockedTimes)
                .HasForeignKey(bt => bt.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(bt => bt.Workstation)
                .WithMany()
                .HasForeignKey(bt => bt.WorkstationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(bt => new { bt.StadiumId, bt.StartTime, bt.EndTime });
        });

        // Favorite
        builder.Entity<Favorite>(entity =>
        {
            entity.HasKey(f => new { f.UserId, f.StadiumId });

            entity.HasOne(f => f.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(f => f.Stadium)
                .WithMany(s => s.Favorites)
                .HasForeignKey(f => f.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Notification
        builder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);

            entity.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(n => new { n.UserId, n.IsRead });
        });

        // NotificationSetting
        builder.Entity<NotificationSetting>(entity =>
        {
            entity.HasKey(ns => ns.Id);

            entity.HasOne(ns => ns.User)
                .WithMany()
                .HasForeignKey(ns => ns.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(ns => new { ns.UserId, ns.Type }).IsUnique();
        });

        // Report
        builder.Entity<Report>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.HasOne(r => r.Reporter)
                .WithMany()
                .HasForeignKey(r => r.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => new { r.EntityType, r.EntityId });
        });

        // ReviewPhoto
        builder.Entity<ReviewPhoto>(entity =>
        {
            entity.HasKey(rp => rp.Id);

            entity.HasOne(rp => rp.Review)
                .WithMany(r => r.Photos)
                .HasForeignKey(rp => rp.ReviewId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // BookingPC
        builder.Entity<BookingPC>(entity =>
        {
            entity.HasKey(bp => bp.Id);

            entity.HasOne(bp => bp.Booking)
                .WithMany(b => b.BookingPCs)
                .HasForeignKey(bp => bp.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(bp => bp.Workstation)
                .WithMany(w => w.BookingPCs)
                .HasForeignKey(bp => bp.WorkstationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(bp => bp.PricePerHour)
                .HasColumnType("decimal(18,2)");
        });

        // BookingAmenity
        builder.Entity<BookingAmenity>(entity =>
        {
            entity.HasKey(ba => ba.Id);

            entity.HasOne(ba => ba.Booking)
                .WithMany(b => b.BookingAmenities)
                .HasForeignKey(ba => ba.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ba => ba.Amenity)
                .WithMany()
                .HasForeignKey(ba => ba.AmenityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(ba => ba.Price)
                .HasColumnType("decimal(18,2)");
        });

        // ComputerClubSpec
        builder.Entity<ComputerClubSpec>(entity =>
        {
            entity.HasKey(cs => cs.Id);

            entity.HasOne(cs => cs.Stadium)
                .WithOne(s => s.ComputerClubSpec)
                .HasForeignKey<ComputerClubSpec>(cs => cs.StadiumId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // PCWorkstation
        builder.Entity<PCWorkstation>(entity =>
        {
            entity.HasKey(w => w.Id);

            entity.HasOne(w => w.Club)
                .WithMany(s => s.Workstations)
                .HasForeignKey(w => w.ClubId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(w => w.PricePerHour)
                .HasColumnType("decimal(18,2)");

            entity.HasIndex(w => new { w.ClubId, w.WorkstationNumber }).IsUnique();
        });

        // SupportedGame
        builder.Entity<SupportedGame>(entity =>
        {
            entity.HasKey(g => g.Id);

            entity.HasOne(g => g.Club)
                .WithMany(s => s.SupportedGames)
                .HasForeignKey(g => g.ClubId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(g => new { g.ClubId, g.GameName }).IsUnique();
        });

        // Tournament
        builder.Entity<Tournament>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.HasOne(t => t.Match)
                .WithMany()
                .HasForeignKey(t => t.MatchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.Winner)
                .WithMany()
                .HasForeignKey(t => t.WinnerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // TournamentMatch
        builder.Entity<TournamentMatch>(entity =>
        {
            entity.HasKey(tm => tm.Id);

            entity.HasOne(tm => tm.Tournament)
                .WithMany(t => t.Matches)
                .HasForeignKey(tm => tm.TournamentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(tm => tm.Player1)
                .WithMany()
                .HasForeignKey(tm => tm.Player1Id)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(tm => tm.Player2)
                .WithMany()
                .HasForeignKey(tm => tm.Player2Id)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(tm => tm.Bracket).HasMaxLength(20).HasDefaultValue("winners");

            entity.HasIndex(tm => new { tm.TournamentId, tm.Bracket, tm.Round, tm.Position });
        });

        // PlayerRating (ELO)
        builder.Entity<PlayerRating>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(r => r.GameName).HasMaxLength(100);

            entity.HasIndex(r => new { r.UserId, r.GameName }).IsUnique();
            entity.HasIndex(r => new { r.GameName, r.Rating });
        });

        // MeetingMessage (чат встречи)
        builder.Entity<MeetingMessage>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.HasOne(m => m.Match)
                .WithMany(x => x.Messages)
                .HasForeignKey(m => m.MatchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(m => m.Text).HasMaxLength(1000);

            entity.HasIndex(m => new { m.MatchId, m.CreatedAt });
        });

        // SystemLog
        builder.Entity<SystemLog>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.HasIndex(l => l.CreatedAt);
        });

        // ApplicationUser - Foreign Key OwnerId в Stadium это string
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(u => u.RefreshToken);
        });
    }
}