using Microsoft.EntityFrameworkCore;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Infrastructure.Persistence;

public class MarketSimDbContext : DbContext, IMarketSimDbContext
{
    #region - - - Constructors - - -

    public MarketSimDbContext(DbContextOptions<MarketSimDbContext> options)
        : base(options)
    {
    }

    #endregion

    #region - - - Properties - - -

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<TradingSession> TradingSessions => Set<TradingSession>();
    public DbSet<SessionDefinition> SessionDefinitions => Set<SessionDefinition>();
    public DbSet<SessionPortfolio> SessionPortfolios => Set<SessionPortfolio>();
    public DbSet<PortfolioSnapshot> PortfolioSnapshots => Set<PortfolioSnapshot>();
    public DbSet<PlayerOrder> PlayerOrders => Set<PlayerOrder>();
    public DbSet<NewsEvent> NewsEvents => Set<NewsEvent>();
    public DbSet<ChallengeRun> ChallengeRuns => Set<ChallengeRun>();

    #endregion

    #region - - - Methods - - -

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(user =>
        {
            user.HasKey(u => u.ID);
            user.Property(u => u.UserName).HasMaxLength(64).IsRequired();
            user.Property(u => u.Email).HasMaxLength(256).IsRequired();
            user.Property(u => u.PasswordHash).HasMaxLength(256); // nullable: SSO users have none
            user.Property(u => u.FirstName).HasMaxLength(128);
            user.Property(u => u.LastName).HasMaxLength(128);
            user.Property(u => u.ProfilePictureRef).HasMaxLength(64);
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.UserName).IsUnique();
        });

        modelBuilder.Entity<Role>(role =>
        {
            role.HasKey(r => r.ID);
            role.Property(r => r.Name).HasMaxLength(64).IsRequired();
            role.Property(r => r.Description).HasMaxLength(256).IsRequired();
            role.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<RefreshToken>(token =>
        {
            token.HasKey(t => t.ID);
            token.Property(t => t.Base64HashCode).HasMaxLength(512).IsRequired();
            token.HasIndex(t => t.Base64HashCode).IsUnique();
            token.HasIndex(t => t.UserID);

            // One user -> many refresh tokens; deleting a user removes their tokens.
            token.HasOne<User>()
                .WithMany()
                .HasForeignKey(t => t.UserID)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Explicit join table (UserRole) so we can seed the admin's role assignment.
        modelBuilder.Entity<User>()
            .HasMany(u => u.Roles)
            .WithMany(r => r.Users)
            .UsingEntity(
                "UserRole",
                l => l.HasOne(typeof(Role)).WithMany().HasForeignKey("RoleID").HasPrincipalKey(nameof(Role.ID)),
                r => r.HasOne(typeof(User)).WithMany().HasForeignKey("UserID").HasPrincipalKey(nameof(User.ID)),
                j =>
                {
                    j.HasKey("UserID", "RoleID");
                    j.HasData(new { UserID = SeedData.AdminUserId, RoleID = SeedData.AdminRoleId });
                });

        modelBuilder.Entity<TradingSession>(session =>
        {
            session.HasKey(s => s.ID);
            session.Property(s => s.UniverseSymbolsJson).HasMaxLength(1024);
            session.Property(s => s.StartingCash).HasPrecision(18, 2);

            // A run keeps its snapshot even if its definition is edited/deleted later.
            session.HasOne<SessionDefinition>()
                .WithMany()
                .HasForeignKey(s => s.DefinitionID)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SessionDefinition>(definition =>
        {
            definition.HasKey(d => d.ID);
            definition.Property(d => d.Name).HasMaxLength(128).IsRequired();
            definition.Property(d => d.Description).HasMaxLength(1024).IsRequired();
            definition.Property(d => d.BaselineDigest).HasMaxLength(64);
            definition.Property(d => d.UniverseSymbolsJson).HasMaxLength(1024);
            definition.Property(d => d.BackplateImageRef).HasMaxLength(64);
            definition.Property(d => d.StartingCash).HasPrecision(18, 2);
            definition.HasIndex(d => d.Name).IsUnique();
        });

        modelBuilder.Entity<SessionPortfolio>(portfolio =>
        {
            portfolio.HasKey(p => p.ID);
            portfolio.Property(p => p.StartingCash).HasPrecision(18, 2);
            portfolio.Property(p => p.Cash).HasPrecision(18, 2);
            portfolio.Property(p => p.RealizedPnL).HasPrecision(18, 2);

            // The core invariant: one portfolio per user per session run.
            portfolio.HasIndex(p => new { p.SessionID, p.UserID }).IsUnique();
            portfolio.HasIndex(p => p.UserID);

            portfolio.HasOne<TradingSession>()
                .WithMany()
                .HasForeignKey(p => p.SessionID)
                .OnDelete(DeleteBehavior.Cascade);

            portfolio.HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.UserID)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PortfolioSnapshot>(snapshot =>
        {
            snapshot.HasKey(s => s.ID);
            snapshot.Property(s => s.Cash).HasPrecision(18, 2);
            snapshot.Property(s => s.Equity).HasPrecision(18, 2);
            snapshot.Property(s => s.RealizedPnL).HasPrecision(18, 2);
            snapshot.Property(s => s.PositionsJson).IsRequired();

            // Replay reads are "give me the series in tick order" — one covering index.
            snapshot.HasIndex(s => new { s.PortfolioID, s.TickIndex });

            snapshot.HasOne<SessionPortfolio>()
                .WithMany()
                .HasForeignKey(s => s.PortfolioID)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlayerOrder>(order =>
        {
            order.HasKey(o => o.ID);
            order.Property(o => o.Symbol).HasMaxLength(16).IsRequired();
            order.Property(o => o.AverageFillPrice).HasPrecision(18, 4);
            order.Property(o => o.LimitPrice).HasPrecision(18, 4);
            order.Property(o => o.TriggerPrice).HasPrecision(18, 4);
            order.Property(o => o.Reason).HasMaxLength(256);

            // The action-log read: one portfolio's orders in tick order.
            order.HasIndex(o => new { o.PortfolioID, o.PlacedAtTick });

            // SessionID/UserID stay plain (indexed) columns — a second FK chain onto
            // TradingSessions/Users would create multiple cascade paths; the portfolio FK
            // already anchors the row's lifetime.
            order.HasIndex(o => new { o.SessionID, o.UserID });

            order.HasOne<SessionPortfolio>()
                .WithMany()
                .HasForeignKey(o => o.PortfolioID)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChallengeRun>(run =>
        {
            run.HasKey(r => r.ID);
            run.Property(r => r.BaselineDigest).HasMaxLength(64);
            run.Property(r => r.StartingCash).HasPrecision(18, 2);
            run.Property(r => r.FinalEquity).HasPrecision(18, 2);
            run.Property(r => r.RealizedPnL).HasPrecision(18, 2);

            // One score per user per session; boards query by (definition, digest).
            run.HasIndex(r => new { r.SessionID, r.UserID }).IsUnique();
            run.HasIndex(r => new { r.DefinitionID, r.BaselineDigest });
        });

        modelBuilder.Entity<NewsEvent>(news =>
        {
            news.HasKey(n => n.ID);
            news.Property(n => n.Sector).HasMaxLength(64).IsRequired();
            news.Property(n => n.Headline).HasMaxLength(256).IsRequired();
            news.Property(n => n.Details).IsRequired();
            news.Property(n => n.Forecasts).IsRequired();
            news.Property(n => n.ExpertOpinions).IsRequired();
            news.Property(n => n.Magnitude).HasPrecision(6, 4);
            news.Property(n => n.FlowOn).IsRequired();
            news.HasIndex(n => n.Sector);
        });

        SeedData.Apply(modelBuilder);
    }

    #endregion
}
