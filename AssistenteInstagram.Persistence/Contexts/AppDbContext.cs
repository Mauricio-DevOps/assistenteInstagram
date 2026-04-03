using AssistenteInstagram.Domain.Entities;
using AssistenteInstagram.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AssistenteInstagram.Persistence.Contexts;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<InstagramAccount> InstagramAccounts => Set<InstagramAccount>();
    public DbSet<ActionRequest> ActionRequests => Set<ActionRequest>();
    public DbSet<ApprovalDecision> ApprovalDecisions => Set<ApprovalDecision>();
    public DbSet<ActionExecution> ActionExecutions => Set<ActionExecution>();
    public DbSet<PostDraft> PostDrafts => Set<PostDraft>();
    public DbSet<PublishedPost> PublishedPosts => Set<PublishedPost>();
    public DbSet<PublishedPostMetric> PublishedPostMetrics => Set<PublishedPostMetric>();
    public DbSet<InstagramConversation> InstagramConversations => Set<InstagramConversation>();
    public DbSet<InstagramDirectMessage> InstagramDirectMessages => Set<InstagramDirectMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureUser(modelBuilder);
        ConfigureInstagramAccount(modelBuilder);
        ConfigureActionRequest(modelBuilder);
        ConfigureApprovalDecision(modelBuilder);
        ConfigureActionExecution(modelBuilder);
        ConfigurePublishedPost(modelBuilder);
        ConfigurePublishedPostMetric(modelBuilder);
        ConfigureInstagramConversation(modelBuilder);
        ConfigureInstagramDirectMessage(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder builder)
    {
        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(200).IsRequired();
        });
    }

    private static void ConfigureInstagramAccount(ModelBuilder builder)
    {
        builder.Entity<InstagramAccount>(entity =>
        {
            entity.ToTable("InstagramAccounts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Username).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ExternalId).HasMaxLength(200);

            entity.HasOne(x => x.User)
                .WithMany(x => x.InstagramAccounts)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.OwnsOne(x => x.AccessToken, navigation =>
            {
                navigation.Property(x => x.Token)
                    .HasColumnName("AccessTokenToken")
                    .HasMaxLength(500);
                navigation.Property(x => x.ExpiresAtUtc)
                    .HasColumnName("AccessTokenExpiresAtUtc");
            });
        });
    }

    private static void ConfigureActionRequest(ModelBuilder builder)
    {
        builder.Entity<ActionRequest>(entity =>
        {
            entity.ToTable("ActionRequests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ActionType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Payload).HasColumnType("nvarchar(max)");
            entity.Property(x => x.RequestedAtUtc).IsRequired();
            entity.Property(x => x.ExpiresAtUtc).IsRequired();
            entity.Property(x => x.Status).HasConversion<int>();

            entity.HasOne(x => x.User)
                .WithMany(x => x.ActionRequests)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.InstagramAccount)
                .WithMany()
                .HasForeignKey(x => x.InstagramAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Decisions)
                .WithOne(x => x.ActionRequest)
                .HasForeignKey(x => x.ActionRequestId);

            entity.HasMany(x => x.Executions)
                .WithOne(x => x.ActionRequest)
                .HasForeignKey(x => x.ActionRequestId);

            entity.Navigation(x => x.Decisions).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Executions).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    private static void ConfigureApprovalDecision(ModelBuilder builder)
    {
        builder.Entity<ApprovalDecision>(entity =>
        {
            entity.ToTable("ApprovalDecisions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Comments).HasColumnType("nvarchar(1000)");
            entity.Property(x => x.DecidedAtUtc).IsRequired();
        });
    }

    private static void ConfigureActionExecution(ModelBuilder builder)
    {
        builder.Entity<ActionExecution>(entity =>
        {
            entity.ToTable("ActionExecutions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Details).HasColumnType("nvarchar(2000)");
        });
    }

    private static void ConfigurePublishedPost(ModelBuilder builder)
    {
        builder.Entity<PublishedPost>(entity =>
        {
            entity.ToTable("PublishedPosts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Caption).HasColumnType("nvarchar(max)");
            entity.Property(x => x.MediaUrl).HasMaxLength(500);
            entity.Property(x => x.ExternalMediaId).HasMaxLength(200);
            entity.Property(x => x.Permalink).HasMaxLength(500);
            entity.Property(x => x.MediaType).HasConversion<int>();
            entity.Property(x => x.PublishedAtUtc).IsRequired();
            entity.Property(x => x.LastMetricsSyncAtUtc);

            entity.HasIndex(x => x.ActionRequestId).IsUnique();

            entity.HasOne<ActionRequest>()
                .WithMany()
                .HasForeignKey(x => x.ActionRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<InstagramAccount>()
                .WithMany()
                .HasForeignKey(x => x.InstagramAccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Metrics)
                .WithOne(x => x.PublishedPost!)
                .HasForeignKey(x => x.PublishedPostId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(x => x.Metrics).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    private static void ConfigurePublishedPostMetric(ModelBuilder builder)
    {
        builder.Entity<PublishedPostMetric>(entity =>
        {
            entity.ToTable("PublishedPostMetrics");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MetricKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.MetricLabel).HasMaxLength(150).IsRequired();
            entity.Property(x => x.MetricValue).HasPrecision(18, 2);
            entity.Property(x => x.Unit).HasMaxLength(20);
            entity.Property(x => x.Source).HasMaxLength(100);
            entity.Property(x => x.CollectedAtUtc).IsRequired();
        });
    }

    private static void ConfigureInstagramConversation(ModelBuilder builder)
    {
        builder.Entity<InstagramConversation>(entity =>
        {
            entity.ToTable("InstagramConversations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ExternalUserId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.LastMessagePreview).HasMaxLength(500);
            entity.Property(x => x.LastMessageAtUtc).IsRequired();
            entity.Property(x => x.UnreadCount).IsRequired();
            entity.Property(x => x.IsArchived).IsRequired();

            entity.HasIndex(x => new { x.InstagramAccountId, x.ExternalUserId }).IsUnique();

            entity.HasOne<InstagramAccount>()
                .WithMany()
                .HasForeignKey(x => x.InstagramAccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Messages)
                .WithOne(x => x.Conversation!)
                .HasForeignKey(x => x.InstagramConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(x => x.Messages).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    private static void ConfigureInstagramDirectMessage(ModelBuilder builder)
    {
        builder.Entity<InstagramDirectMessage>(entity =>
        {
            entity.ToTable("InstagramDirectMessages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ExternalMessageId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Body).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(x => x.RawPayload).HasColumnType("nvarchar(max)");
            entity.Property(x => x.Direction).HasConversion<int>();
            entity.Property(x => x.SentAtUtc).IsRequired();
            entity.Property(x => x.IsRead).IsRequired();
        });
    }
}
