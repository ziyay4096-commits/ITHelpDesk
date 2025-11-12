using ITHelpDesk.ServiceDesk.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Data;

public class ServiceDeskDbContext : DbContext
{
    public ServiceDeskDbContext(DbContextOptions<ServiceDeskDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketHistory> TicketHistory => Set<TicketHistory>();
    public DbSet<Worklog> Worklogs => Set<Worklog>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Sla> Slas => Set<Sla>();
    public DbSet<Calendar> Calendars => Set<Calendar>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<SlaBreach> SlaBreaches => Set<SlaBreach>();
    public DbSet<SlaAudit> SlaAudits => Set<SlaAudit>();
    public DbSet<ConfigurationItem> ConfigurationItems => Set<ConfigurationItem>();
    public DbSet<TicketConfigurationItem> TicketConfigurationItems => Set<TicketConfigurationItem>();
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<ArticleFeedback> ArticleFeedback => Set<ArticleFeedback>();
    public DbSet<KnowledgeArticleAudit> KnowledgeArticleAudits => Set<KnowledgeArticleAudit>();
    public DbSet<HeartbeatEvent> HeartbeatEvents => Set<HeartbeatEvent>();
    public DbSet<PerfMetricIngest> PerfMetricIngest => Set<PerfMetricIngest>();
    public DbSet<AgentLog> AgentLogs => Set<AgentLog>();
    public DbSet<AgentCommand> AgentCommands => Set<AgentCommand>();
    public DbSet<AgentDevice> AgentDevices => Set<AgentDevice>();
    public DbSet<AgentPolicy> AgentPolicies => Set<AgentPolicy>();
    public DbSet<AgentRuntime> AgentRuntimes => Set<AgentRuntime>();
    public DbSet<AgentAlert> AgentAlerts => Set<AgentAlert>();
    public DbSet<CleanupLog> CleanupLogs => Set<CleanupLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureUser(modelBuilder);
        ConfigureTeam(modelBuilder);
        ConfigureTicket(modelBuilder);
        ConfigureTicketHistory(modelBuilder);
        ConfigureWorklog(modelBuilder);
        ConfigureAttachment(modelBuilder);
        ConfigureCalendar(modelBuilder);
        ConfigureHoliday(modelBuilder);
        ConfigureSla(modelBuilder);
        ConfigureSlaBreach(modelBuilder);
        ConfigureSlaAudit(modelBuilder);
        ConfigureConfigurationItem(modelBuilder);
        ConfigureTicketConfigurationItem(modelBuilder);
        ConfigureKnowledgeArticle(modelBuilder);
        ConfigureKnowledgeArticleAudit(modelBuilder);
        ConfigureArticleFeedback(modelBuilder);
        ConfigureHeartbeat(modelBuilder);
        ConfigurePerfMetricIngest(modelBuilder);
        ConfigureAgentLog(modelBuilder);
        ConfigureAgentCommand(modelBuilder);
        ConfigureAgentDevice(modelBuilder);
        ConfigureAgentPolicy(modelBuilder);
        ConfigureAgentRuntime(modelBuilder);
        ConfigureAgentAlert(modelBuilder);
        ConfigureCleanupLog(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();
        entity.ToTable("User", "svc");
        entity.HasKey(u => u.UserId);
        entity.Property(u => u.Email).HasMaxLength(255);
        entity.Property(u => u.FirstName).HasMaxLength(100);
        entity.Property(u => u.LastName).HasMaxLength(100);
        entity.Property(u => u.CreatedUtc).HasColumnType("datetime2");
        entity.Property(u => u.UpdatedUtc).HasColumnType("datetime2");
    }

    private static void ConfigureTeam(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Team>();
        entity.ToTable("Team", "svc");
        entity.HasKey(t => t.TeamId);
        entity.Property(t => t.Name).HasMaxLength(150);
        entity.Property(t => t.CreatedUtc).HasColumnType("datetime2");
        entity.Property(t => t.UpdatedUtc).HasColumnType("datetime2");
    }

    private static void ConfigureTicket(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Ticket>();
        entity.ToTable("Ticket", "svc");
        entity.HasKey(t => t.TicketId);

        entity.Property(t => t.TicketNumber).HasMaxLength(30);
        entity.Property(t => t.Title).HasMaxLength(200);
        entity.Property(t => t.Status).HasMaxLength(50);
        entity.Property(t => t.Priority).HasMaxLength(20);
        entity.Property(t => t.Category).HasMaxLength(100);
        entity.Property(t => t.Subcategory).HasMaxLength(100);
        entity.Property(t => t.Source).HasMaxLength(50);
        entity.Property(t => t.Impact).HasMaxLength(20);
        entity.Property(t => t.Urgency).HasMaxLength(20);
        entity.Property(t => t.Tags).HasMaxLength(400);
        entity.Property(t => t.CreatedUtc).HasColumnType("datetime2");
        entity.Property(t => t.UpdatedUtc).HasColumnType("datetime2");
        entity.Property(t => t.DueUtc).HasColumnType("datetime2");
        entity.Property(t => t.FirstResponseUtc).HasColumnType("datetime2");
        entity.Property(t => t.ResolvedUtc).HasColumnType("datetime2");
        entity.Property(t => t.ClosedUtc).HasColumnType("datetime2");
        entity.Property(t => t.PendingReason).HasMaxLength(500);
        entity.Property(t => t.ResolutionSummary).HasMaxLength(1000);

        entity.HasOne(t => t.Requester)
              .WithMany(u => u.RequestedTickets)
              .HasForeignKey(t => t.RequesterId)
              .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(t => t.OwnerTeam)
              .WithMany(team => team.Tickets)
              .HasForeignKey(t => t.OwnerTeamId)
              .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(t => t.AssignedUser)
              .WithMany(u => u.AssignedTickets)
              .HasForeignKey(t => t.AssignedUserId)
              .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(t => t.Sla)
              .WithMany(s => s.Tickets)
              .HasForeignKey(t => t.SlaId)
              .OnDelete(DeleteBehavior.SetNull);
        
        entity.HasMany(t => t.TicketConfigurationItems)
              .WithOne(tci => tci.Ticket)
              .HasForeignKey(tci => tci.TicketId);
    }

    private static void ConfigureTicketHistory(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TicketHistory>();
        entity.ToTable("TicketHistory", "svc");
        entity.HasKey(th => th.TicketHistoryId);
        entity.Property(th => th.ChangeType).HasMaxLength(100);
        entity.Property(th => th.FieldName).HasMaxLength(100);
        entity.Property(th => th.CreatedUtc).HasColumnType("datetime2");

        entity.HasOne(th => th.Ticket)
              .WithMany(t => t.History)
              .HasForeignKey(th => th.TicketId)
              .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(th => th.ChangedBy)
              .WithMany(u => u.HistoryEntries)
              .HasForeignKey(th => th.ChangedByUserId)
              .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureWorklog(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Worklog>();
        entity.ToTable("Worklog", "svc");
        entity.HasKey(w => w.WorklogId);
        entity.Property(w => w.WorkDateUtc).HasColumnType("datetime2");
        entity.Property(w => w.EntryType).HasMaxLength(50);
        entity.Property(w => w.IsCustomerVisible).HasDefaultValue(false);

        entity.HasOne(w => w.Ticket)
              .WithMany(t => t.Worklogs)
              .HasForeignKey(w => w.TicketId)
              .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(w => w.User)
              .WithMany(u => u.Worklogs)
              .HasForeignKey(w => w.UserId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureAttachment(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Attachment>();
        entity.ToTable("Attachment", "svc");
        entity.HasKey(a => a.AttachmentId);
        entity.Property(a => a.FileName).HasMaxLength(255);
        entity.Property(a => a.ContentType).HasMaxLength(100);
        entity.Property(a => a.StoragePath).HasMaxLength(400);
        entity.Property(a => a.UploadedUtc).HasColumnType("datetime2");

        entity.HasOne(a => a.Ticket)
              .WithMany(t => t.Attachments)
              .HasForeignKey(a => a.TicketId)
              .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(a => a.UploadedBy)
              .WithMany(u => u.Attachments)
              .HasForeignKey(a => a.UploadedByUserId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureCalendar(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Calendar>();
        entity.ToTable("Calendar", "svc");
        entity.HasKey(c => c.CalendarId);
        entity.Property(c => c.Name).HasMaxLength(150);
        entity.Property(c => c.TimeZoneId).HasMaxLength(100);
        entity.Property(c => c.CreatedUtc).HasColumnType("datetime2");
        entity.Property(c => c.UpdatedUtc).HasColumnType("datetime2");
    }

    private static void ConfigureHoliday(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Holiday>();
        entity.ToTable("Holiday", "svc");
        entity.HasKey(h => h.HolidayId);
        entity.Property(h => h.Name).HasMaxLength(150);
        entity.Property(h => h.HolidayDate).HasColumnType("date");
        entity.HasOne(h => h.Calendar)
              .WithMany(c => c.Holidays)
              .HasForeignKey(h => h.CalendarId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureSla(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Sla>();
        entity.ToTable("SLA", "svc");
        entity.HasKey(s => s.SlaId);
        entity.Property(s => s.Name).HasMaxLength(150);
        entity.Property(s => s.Description).HasMaxLength(400);
        entity.Property(s => s.Priority).HasMaxLength(20);
        entity.Property(s => s.Status).HasMaxLength(50).HasDefaultValue(SlaStatus.Draft);
        entity.Property(s => s.CreatedUtc).HasColumnType("datetime2");
        entity.Property(s => s.UpdatedUtc).HasColumnType("datetime2");
        entity.Property(s => s.ApprovedUtc).HasColumnType("datetime2");
        entity.HasOne(s => s.Calendar)
              .WithMany(c => c.Slas)
              .HasForeignKey(s => s.CalendarId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureSlaBreach(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SlaBreach>();
        entity.ToTable("SLABreach", "svc");
        entity.HasKey(b => b.SlaBreachId);
        entity.Property(b => b.BreachType).HasMaxLength(50);
        entity.Property(b => b.TargetUtc).HasColumnType("datetime2");
        entity.Property(b => b.OccurredUtc).HasColumnType("datetime2");
        entity.Property(b => b.NotifiedUtc).HasColumnType("datetime2");
        entity.Property(b => b.ResolvedUtc).HasColumnType("datetime2");

        entity.HasOne(b => b.Ticket)
              .WithMany(t => t.SlaBreaches)
              .HasForeignKey(b => b.TicketId)
              .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(b => b.Sla)
              .WithMany(s => s.Breaches)
              .HasForeignKey(b => b.SlaId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureSlaAudit(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SlaAudit>();
        entity.ToTable("SlaAudit", "svc");
        entity.HasKey(a => a.SlaAuditId);
        entity.Property(a => a.ChangeType).HasMaxLength(100);
        entity.Property(a => a.Notes).HasMaxLength(1000);
        entity.Property(a => a.CreatedUtc).HasColumnType("datetime2");

        entity.HasOne(a => a.Sla)
              .WithMany(s => s.AuditLog)
              .HasForeignKey(a => a.SlaId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureConfigurationItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ConfigurationItem>();
        entity.ToTable("ConfigurationItem", "svc");
        entity.HasKey(ci => ci.ConfigurationItemId);
        entity.Property(ci => ci.CiKey).HasColumnName("CIKey").HasMaxLength(100);
        entity.Property(ci => ci.Name).HasMaxLength(200);
        entity.Property(ci => ci.CiType).HasColumnName("CIType").HasMaxLength(100);
        entity.Property(ci => ci.Status).HasMaxLength(50);
        entity.Property(ci => ci.Environment).HasMaxLength(50);
        entity.Property(ci => ci.CreatedUtc).HasColumnType("datetime2");
        entity.Property(ci => ci.UpdatedUtc).HasColumnType("datetime2");

        entity.HasOne(ci => ci.OwnerTeam)
              .WithMany()
              .HasForeignKey(ci => ci.OwnerTeamId)
              .OnDelete(DeleteBehavior.SetNull);

        entity.HasOne(ci => ci.Parent)
              .WithMany(ci => ci.Children)
              .HasForeignKey(ci => ci.ParentCiId)
              .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureTicketConfigurationItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TicketConfigurationItem>();
        entity.ToTable("TicketCI", "svc");
        entity.HasKey(tci => new { tci.TicketId, tci.ConfigurationItemId });
        entity.Property(tci => tci.RelationshipType).HasMaxLength(50);
        entity.Property(tci => tci.LinkedUtc).HasColumnType("datetime2");

        entity.HasOne(tci => tci.ConfigurationItem)
              .WithMany(ci => ci.TicketLinks)
              .HasForeignKey(tci => tci.ConfigurationItemId)
              .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(tci => tci.LinkedBy)
              .WithMany()
              .HasForeignKey(tci => tci.LinkedByUserId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureKnowledgeArticle(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<KnowledgeArticle>();
        entity.ToTable("KnowledgeArticle", "svc");
        entity.HasKey(ka => ka.KnowledgeArticleId);
        entity.Property(ka => ka.ArticleNumber).HasMaxLength(30);
        entity.Property(ka => ka.Title).HasMaxLength(200);
        entity.Property(ka => ka.Category).HasMaxLength(100);
        entity.Property(ka => ka.Tags).HasMaxLength(400);
        entity.Property(ka => ka.Status).HasMaxLength(50).HasDefaultValue(KnowledgeArticleStatus.Draft);
        entity.Property(ka => ka.CreatedUtc).HasColumnType("datetime2");
        entity.Property(ka => ka.UpdatedUtc).HasColumnType("datetime2");
        entity.Property(ka => ka.PublishRequestedUtc).HasColumnType("datetime2");
        entity.Property(ka => ka.ApprovedUtc).HasColumnType("datetime2");
        entity.Property(ka => ka.PublishedUtc).HasColumnType("datetime2");

        entity.HasOne(ka => ka.Owner)
              .WithMany()
              .HasForeignKey(ka => ka.OwnerUserId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureArticleFeedback(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ArticleFeedback>();
        entity.ToTable("ArticleFeedback", "svc");
        entity.HasKey(af => af.ArticleFeedbackId);
        entity.Property(af => af.SubmittedUtc).HasColumnType("datetime2");
        entity.Property(af => af.Rating).HasColumnType("tinyint");

        entity.HasOne(af => af.Article)
              .WithMany(ka => ka.Feedback)
              .HasForeignKey(af => af.KnowledgeArticleId)
              .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(af => af.SubmittedBy)
              .WithMany()
              .HasForeignKey(af => af.SubmittedByUserId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureHeartbeat(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<HeartbeatEvent>();
        entity.ToTable("Heartbeatingest", "ops");
        entity.HasKey(h => h.Id);
        entity.Property(h => h.TsUtc).HasColumnType("datetime2");
    }

    private static void ConfigurePerfMetricIngest(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PerfMetricIngest>();
        entity.ToTable("PerfMetricIngest", "perf");
        entity.HasKey(p => p.Id);
        entity.Property(p => p.MetricName).HasMaxLength(100);
        entity.Property(p => p.TsUtc).HasColumnType("datetime2");
    }

    private static void ConfigureAgentLog(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgentLog>();
        entity.ToTable("AgentLogs", "ops");
        entity.HasKey(a => a.LogId);
        entity.Property(a => a.Level).HasMaxLength(50);
        entity.Property(a => a.TimestampUtc).HasColumnType("datetime2");
        entity.Property(a => a.Machine).HasMaxLength(200);
        entity.Property(a => a.Source).HasMaxLength(200);
        entity.Property(a => a.Process).HasMaxLength(200);
    }

    private static void ConfigureAgentCommand(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgentCommand>();
        entity.ToTable("Commands", "ops");
        entity.HasKey(c => c.AgentCommandId);
        entity.Property(c => c.CommandType).HasMaxLength(100);
        entity.Property(c => c.Status).HasMaxLength(50).HasDefaultValue(AgentCommandStatus.Pending);
        entity.Property(c => c.Payload).HasColumnType("nvarchar(max)");
        entity.Property(c => c.ResultJson).HasColumnType("nvarchar(max)");
        entity.Property(c => c.FailureReason).HasColumnType("nvarchar(1000)");
        entity.Property(c => c.CreatedUtc).HasColumnType("datetime2");
        entity.Property(c => c.StartedUtc).HasColumnType("datetime2");
        entity.Property(c => c.CompletedUtc).HasColumnType("datetime2");
        entity.Property(c => c.LeaseToken).HasDefaultValueSql("NEWID()");
        entity.Property(c => c.RetryCount).HasDefaultValue(0);
        entity.Property(c => c.MaxRetryCount).HasDefaultValue(3);
        entity.HasOne(c => c.AgentDevice)
              .WithMany(d => d.Commands)
              .HasForeignKey(c => c.KartId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureKnowledgeArticleAudit(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<KnowledgeArticleAudit>();
        entity.ToTable("KnowledgeArticleAudit", "svc");
        entity.HasKey(a => a.KnowledgeArticleAuditId);
        entity.Property(a => a.ActionType).HasMaxLength(100);
        entity.Property(a => a.Notes).HasMaxLength(1000);
        entity.Property(a => a.CreatedUtc).HasColumnType("datetime2");

        entity.HasOne(a => a.Article)
              .WithMany(ka => ka.AuditLog)
              .HasForeignKey(a => a.KnowledgeArticleId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAgentDevice(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgentDevice>();
        entity.ToTable("Kartlar", "core");
        entity.HasKey(d => d.AgentDeviceId);
        entity.Property(d => d.AgentDeviceId).HasColumnName("KartId");
        entity.Property(d => d.ExternalId).HasMaxLength(100);
        entity.Property(d => d.Hostname).HasMaxLength(200);
        entity.Property(d => d.MachineName).HasMaxLength(200);
        entity.Property(d => d.OperatingSystem).HasMaxLength(200);
        entity.Property(d => d.OsVersion).HasMaxLength(100);
        entity.Property(d => d.Environment).HasMaxLength(100);
        entity.Property(d => d.CreatedUtc).HasColumnType("datetime2");
        entity.Property(d => d.UpdatedUtc).HasColumnType("datetime2");
        entity.Property(d => d.LastSeenUtc).HasColumnType("datetime2");
        entity.Property(d => d.IsActive).HasDefaultValue(true);

        entity.HasOne(d => d.AssignedPolicy)
              .WithMany(p => p.AssignedDevices)
              .HasForeignKey(d => d.AgentPolicyId)
              .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureAgentPolicy(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgentPolicy>();
        entity.ToTable("AgentPolicy", "core");
        entity.HasKey(p => p.AgentPolicyId);
        entity.Property(p => p.Name).HasMaxLength(150);
        entity.Property(p => p.Description).HasMaxLength(400);
        entity.Property(p => p.HeartbeatIntervalSeconds).HasDefaultValue(300);
        entity.Property(p => p.PerformanceIntervalSeconds).HasDefaultValue(60);
        entity.Property(p => p.InventoryIntervalMinutes).HasDefaultValue(60);
        entity.Property(p => p.ConfigurationJson).HasColumnType("nvarchar(max)");
        entity.Property(p => p.IsActive).HasDefaultValue(true);
        entity.Property(p => p.CreatedUtc).HasColumnType("datetime2");
        entity.Property(p => p.UpdatedUtc).HasColumnType("datetime2");
    }

    private static void ConfigureAgentRuntime(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgentRuntime>();
        entity.ToTable("AgentRuntime", "core");
        entity.HasKey(r => r.AgentRuntimeId);
        entity.Property(r => r.AgentVersion).HasMaxLength(100);
        entity.Property(r => r.OperatingUser).HasMaxLength(200);
        entity.Property(r => r.IpAddress).HasMaxLength(100);
        entity.Property(r => r.MacAddress).HasMaxLength(100);
        entity.Property(r => r.PolicyVersion).HasMaxLength(50);
        entity.Property(r => r.RegisteredUtc).HasColumnType("datetime2");
        entity.Property(r => r.LastCheckInUtc).HasColumnType("datetime2");

        entity.HasOne(r => r.AgentDevice)
              .WithMany(d => d.AgentRuntimes)
              .HasForeignKey(r => r.AgentDeviceId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAgentAlert(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgentAlert>();
        entity.ToTable("Alerts", "ops");
        entity.HasKey(a => a.AgentAlertId);
        entity.Property(a => a.AlertType).HasMaxLength(100);
        entity.Property(a => a.Severity).HasMaxLength(50).HasDefaultValue("Info");
        entity.Property(a => a.MetricName).HasMaxLength(100);
        entity.Property(a => a.Message).HasMaxLength(1000);
        entity.Property(a => a.CreatedUtc).HasColumnType("datetime2");
        entity.Property(a => a.ResolvedUtc).HasColumnType("datetime2");
        entity.Property(a => a.ResolutionNotes).HasMaxLength(1000);

        entity.HasOne(a => a.AgentDevice)
              .WithMany(d => d.Alerts)
              .HasForeignKey(a => a.AgentDeviceId)
              .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCleanupLog(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CleanupLog>();
        entity.ToTable("CleanupLog", "ops");
        entity.HasKey(c => c.CleanupLogId);
        entity.Property(c => c.TaskName).HasMaxLength(200);
        entity.Property(c => c.Status).HasMaxLength(50).HasDefaultValue("Success");
        entity.Property(c => c.Details).HasColumnType("nvarchar(max)");
        entity.Property(c => c.StartedUtc).HasColumnType("datetime2");
        entity.Property(c => c.CompletedUtc).HasColumnType("datetime2");
    }
}

