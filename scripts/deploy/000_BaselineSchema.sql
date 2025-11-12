/*
    000_BaselineSchema.sql
    ----------------------
    Idempotent DDL script that creates the foundational schemas and tables
    required before EF Core migrations (e.g. AgentCore) are applied.

    This script is intended for production/QA setup where the initial schema
    needs to exist prior to applying incremental migrations.
*/

SET NOCOUNT ON;

/* -----------------------------------------------------------------------
   Schemas
   --------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'svc')
    EXEC('CREATE SCHEMA svc AUTHORIZATION dbo;');

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'ops')
    EXEC('CREATE SCHEMA ops AUTHORIZATION dbo;');

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'perf')
    EXEC('CREATE SCHEMA perf AUTHORIZATION dbo;');

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'core')
    EXEC('CREATE SCHEMA core AUTHORIZATION dbo;');

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'inv')
    EXEC('CREATE SCHEMA inv AUTHORIZATION dbo;');

/* -----------------------------------------------------------------------
   svc schema tables
   --------------------------------------------------------------------- */
IF OBJECT_ID('svc.User', 'U') IS NULL
BEGIN
    CREATE TABLE svc.[User] (
        UserId            INT            IDENTITY(1,1)    NOT NULL,
        ExternalId        NVARCHAR(100)  NULL,
        FirstName         NVARCHAR(100)  NOT NULL,
        LastName          NVARCHAR(100)  NOT NULL,
        Email             NVARCHAR(255)  NOT NULL,
        Phone             NVARCHAR(50)   NULL,
        Department        NVARCHAR(100)  NULL,
        PreferredLocale   NVARCHAR(50)   NULL,
        IsActive          BIT            NOT NULL         DEFAULT 1,
        CreatedUtc        DATETIME2      NOT NULL,
        UpdatedUtc        DATETIME2      NOT NULL,
        CONSTRAINT PK_User PRIMARY KEY CLUSTERED (UserId)
    );
END;

IF OBJECT_ID('svc.Team', 'U') IS NULL
BEGIN
    CREATE TABLE svc.Team (
        TeamId       INT            IDENTITY(1,1) NOT NULL,
        Name         NVARCHAR(150)  NOT NULL,
        Description  NVARCHAR(400)  NULL,
        CreatedUtc   DATETIME2      NOT NULL,
        UpdatedUtc   DATETIME2      NOT NULL,
        CONSTRAINT PK_Team PRIMARY KEY CLUSTERED (TeamId)
    );
END;

IF OBJECT_ID('svc.Calendar', 'U') IS NULL
BEGIN
    CREATE TABLE svc.Calendar (
        CalendarId   INT            IDENTITY(1,1) NOT NULL,
        Name         NVARCHAR(150)  NOT NULL,
        TimeZoneId   NVARCHAR(100)  NOT NULL,
        CreatedUtc   DATETIME2      NOT NULL,
        UpdatedUtc   DATETIME2      NOT NULL,
        CONSTRAINT PK_Calendar PRIMARY KEY CLUSTERED (CalendarId)
    );
END;

IF OBJECT_ID('svc.Holiday', 'U') IS NULL
BEGIN
    CREATE TABLE svc.Holiday (
        HolidayId    INT            IDENTITY(1,1) NOT NULL,
        CalendarId   INT            NOT NULL,
        Name         NVARCHAR(150)  NOT NULL,
        HolidayDate  DATE           NOT NULL,
        CONSTRAINT PK_Holiday PRIMARY KEY CLUSTERED (HolidayId)
    );

    ALTER TABLE svc.Holiday
        ADD CONSTRAINT FK_Holiday_Calendar
        FOREIGN KEY (CalendarId) REFERENCES svc.Calendar(CalendarId)
        ON DELETE CASCADE;
END;

IF OBJECT_ID('svc.SLA', 'U') IS NULL
BEGIN
    CREATE TABLE svc.SLA (
        SlaId                INT           IDENTITY(1,1) NOT NULL,
        Name                 NVARCHAR(150) NOT NULL,
        Description          NVARCHAR(400) NULL,
        Priority             NVARCHAR(20)  NULL,
        TargetResponseMin    INT           NULL,
        TargetResolutionMin  INT           NULL,
        CalendarId           INT           NULL,
        Status               NVARCHAR(50)  NOT NULL DEFAULT 'Draft',
        IsActive             BIT           NOT NULL DEFAULT 0,
        ApprovedByUserId     INT           NULL,
        ApprovedUtc          DATETIME2     NULL,
        CreatedUtc           DATETIME2     NOT NULL,
        UpdatedUtc           DATETIME2     NOT NULL,
        CONSTRAINT PK_SLA PRIMARY KEY CLUSTERED (SlaId)
    );

    ALTER TABLE svc.SLA
        ADD CONSTRAINT FK_SLA_Calendar
        FOREIGN KEY (CalendarId) REFERENCES svc.Calendar(CalendarId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.Ticket', 'U') IS NULL
BEGIN
    CREATE TABLE svc.Ticket (
        TicketId          BIGINT          IDENTITY(1,1) NOT NULL,
        TicketNumber      NVARCHAR(30)    NOT NULL,
        Title             NVARCHAR(200)   NOT NULL,
        Description       NVARCHAR(MAX)   NULL,
        Status            NVARCHAR(50)    NOT NULL DEFAULT 'New',
        Priority          NVARCHAR(20)    NOT NULL DEFAULT 'Medium',
        Category          NVARCHAR(100)   NULL,
        Subcategory       NVARCHAR(100)   NULL,
        RequesterId       INT             NOT NULL,
        OwnerTeamId       INT             NULL,
        AssignedUserId    INT             NULL,
        SlaId             INT             NULL,
        DueUtc            DATETIME2       NULL,
        FirstResponseUtc  DATETIME2       NULL,
        ResolvedUtc       DATETIME2       NULL,
        ClosedUtc         DATETIME2       NULL,
        PendingReason     NVARCHAR(500)   NULL,
        ResolutionSummary NVARCHAR(1000)  NULL,
        Source            NVARCHAR(50)    NULL,
        Impact            NVARCHAR(20)    NULL,
        Urgency           NVARCHAR(20)    NULL,
        Tags              NVARCHAR(400)   NULL,
        CreatedUtc        DATETIME2       NOT NULL,
        UpdatedUtc        DATETIME2       NOT NULL,
        CONSTRAINT PK_Ticket PRIMARY KEY CLUSTERED (TicketId)
    );

    ALTER TABLE svc.Ticket
        ADD CONSTRAINT FK_Ticket_Requester
        FOREIGN KEY (RequesterId) REFERENCES svc.[User](UserId)
        ON DELETE RESTRICT;

    ALTER TABLE svc.Ticket
        ADD CONSTRAINT FK_Ticket_OwnerTeam
        FOREIGN KEY (OwnerTeamId) REFERENCES svc.Team(TeamId)
        ON DELETE RESTRICT;

    ALTER TABLE svc.Ticket
        ADD CONSTRAINT FK_Ticket_AssignedUser
        FOREIGN KEY (AssignedUserId) REFERENCES svc.[User](UserId)
        ON DELETE RESTRICT;

    ALTER TABLE svc.Ticket
        ADD CONSTRAINT FK_Ticket_Sla
        FOREIGN KEY (SlaId) REFERENCES svc.SLA(SlaId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.TicketHistory', 'U') IS NULL
BEGIN
    CREATE TABLE svc.TicketHistory (
        TicketHistoryId BIGINT        IDENTITY(1,1) NOT NULL,
        TicketId        BIGINT        NOT NULL,
        ChangeType      NVARCHAR(100) NOT NULL,
        FieldName       NVARCHAR(100) NULL,
        OldValue        NVARCHAR(MAX) NULL,
        NewValue        NVARCHAR(MAX) NULL,
        ChangedByUserId INT           NULL,
        CreatedUtc      DATETIME2     NOT NULL,
        CONSTRAINT PK_TicketHistory PRIMARY KEY CLUSTERED (TicketHistoryId)
    );

    ALTER TABLE svc.TicketHistory
        ADD CONSTRAINT FK_TicketHistory_Ticket
        FOREIGN KEY (TicketId) REFERENCES svc.Ticket(TicketId)
        ON DELETE CASCADE;

    ALTER TABLE svc.TicketHistory
        ADD CONSTRAINT FK_TicketHistory_User
        FOREIGN KEY (ChangedByUserId) REFERENCES svc.[User](UserId)
        ON DELETE RESTRICT;
END;

IF OBJECT_ID('svc.Worklog', 'U') IS NULL
BEGIN
    CREATE TABLE svc.Worklog (
        WorklogId   BIGINT        IDENTITY(1,1) NOT NULL,
        TicketId    BIGINT        NOT NULL,
        UserId      INT           NULL,
        Description NVARCHAR(MAX) NULL,
        EntryType   NVARCHAR(50)  NULL,
        TimeSpent   INT           NULL,
        WorkDateUtc DATETIME2     NOT NULL,
        IsCustomerVisible BIT     NOT NULL DEFAULT 0,
        CreatedUtc  DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Worklog PRIMARY KEY CLUSTERED (WorklogId)
    );

    ALTER TABLE svc.Worklog
        ADD CONSTRAINT FK_Worklog_Ticket
        FOREIGN KEY (TicketId) REFERENCES svc.Ticket(TicketId)
        ON DELETE CASCADE;

    ALTER TABLE svc.Worklog
        ADD CONSTRAINT FK_Worklog_User
        FOREIGN KEY (UserId) REFERENCES svc.[User](UserId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.Attachment', 'U') IS NULL
BEGIN
    CREATE TABLE svc.Attachment (
        AttachmentId    BIGINT         IDENTITY(1,1) NOT NULL,
        TicketId        BIGINT         NOT NULL,
        UploadedByUserId INT           NULL,
        FileName        NVARCHAR(255)  NOT NULL,
        ContentType     NVARCHAR(100)  NOT NULL,
        StoragePath     NVARCHAR(400)  NOT NULL,
        UploadedUtc     DATETIME2      NOT NULL,
        CONSTRAINT PK_Attachment PRIMARY KEY CLUSTERED (AttachmentId)
    );

    ALTER TABLE svc.Attachment
        ADD CONSTRAINT FK_Attachment_Ticket
        FOREIGN KEY (TicketId) REFERENCES svc.Ticket(TicketId)
        ON DELETE CASCADE;

    ALTER TABLE svc.Attachment
        ADD CONSTRAINT FK_Attachment_User
        FOREIGN KEY (UploadedByUserId) REFERENCES svc.[User](UserId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.ConfigurationItem', 'U') IS NULL
BEGIN
    CREATE TABLE svc.ConfigurationItem (
        ConfigurationItemId BIGINT         IDENTITY(1,1) NOT NULL,
        CIKey               NVARCHAR(100)  NOT NULL,
        Name                NVARCHAR(200)  NOT NULL,
        CIType              NVARCHAR(100)  NOT NULL,
        Status              NVARCHAR(50)   NULL,
        Environment         NVARCHAR(50)   NULL,
        OwnerTeamId         INT            NULL,
        ParentCiId          BIGINT         NULL,
        CreatedUtc          DATETIME2      NOT NULL,
        UpdatedUtc          DATETIME2      NOT NULL,
        CONSTRAINT PK_ConfigurationItem PRIMARY KEY CLUSTERED (ConfigurationItemId)
    );

    ALTER TABLE svc.ConfigurationItem
        ADD CONSTRAINT FK_ConfigurationItem_Team
        FOREIGN KEY (OwnerTeamId) REFERENCES svc.Team(TeamId)
        ON DELETE SET NULL;

    ALTER TABLE svc.ConfigurationItem
        ADD CONSTRAINT FK_ConfigurationItem_Parent
        FOREIGN KEY (ParentCiId) REFERENCES svc.ConfigurationItem(ConfigurationItemId)
        ON DELETE RESTRICT;
END;

IF OBJECT_ID('svc.TicketCI', 'U') IS NULL
BEGIN
    CREATE TABLE svc.TicketCI (
        TicketId            BIGINT       NOT NULL,
        ConfigurationItemId BIGINT       NOT NULL,
        LinkedByUserId      INT          NULL,
        RelationshipType    NVARCHAR(50) NULL,
        LinkedUtc           DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_TicketCI PRIMARY KEY CLUSTERED (TicketId, ConfigurationItemId)
    );

    ALTER TABLE svc.TicketCI
        ADD CONSTRAINT FK_TicketCI_Ticket
        FOREIGN KEY (TicketId) REFERENCES svc.Ticket(TicketId)
        ON DELETE CASCADE;

    ALTER TABLE svc.TicketCI
        ADD CONSTRAINT FK_TicketCI_ConfigItem
        FOREIGN KEY (ConfigurationItemId) REFERENCES svc.ConfigurationItem(ConfigurationItemId)
        ON DELETE CASCADE;

    ALTER TABLE svc.TicketCI
        ADD CONSTRAINT FK_TicketCI_User
        FOREIGN KEY (LinkedByUserId) REFERENCES svc.[User](UserId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.KnowledgeArticle', 'U') IS NULL
BEGIN
    CREATE TABLE svc.KnowledgeArticle (
        KnowledgeArticleId BIGINT         IDENTITY(1,1) NOT NULL,
        ArticleNumber      NVARCHAR(30)   NOT NULL,
        Title              NVARCHAR(200)  NOT NULL,
        Content            NVARCHAR(MAX)  NULL,
        Category           NVARCHAR(100)  NULL,
        Tags               NVARCHAR(400)  NULL,
        Status             NVARCHAR(50)   NOT NULL DEFAULT 'Draft',
        OwnerUserId        INT            NULL,
        CreatedUtc         DATETIME2      NOT NULL,
        UpdatedUtc         DATETIME2      NOT NULL,
        PublishRequestedUtc DATETIME2     NULL,
        ApprovedUtc        DATETIME2      NULL,
        PublishedUtc       DATETIME2      NULL,
        CONSTRAINT PK_KnowledgeArticle PRIMARY KEY CLUSTERED (KnowledgeArticleId)
    );

    ALTER TABLE svc.KnowledgeArticle
        ADD CONSTRAINT FK_KnowledgeArticle_Owner
        FOREIGN KEY (OwnerUserId) REFERENCES svc.[User](UserId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.KnowledgeArticleAudit', 'U') IS NULL
BEGIN
    CREATE TABLE svc.KnowledgeArticleAudit (
        KnowledgeArticleAuditId BIGINT         IDENTITY(1,1) NOT NULL,
        KnowledgeArticleId      BIGINT         NOT NULL,
        ActionType              NVARCHAR(100)  NOT NULL,
        Notes                   NVARCHAR(1000) NULL,
        CreatedUtc              DATETIME2      NOT NULL,
        CONSTRAINT PK_KnowledgeArticleAudit PRIMARY KEY CLUSTERED (KnowledgeArticleAuditId)
    );

    ALTER TABLE svc.KnowledgeArticleAudit
        ADD CONSTRAINT FK_KnowledgeArticleAudit_Article
        FOREIGN KEY (KnowledgeArticleId) REFERENCES svc.KnowledgeArticle(KnowledgeArticleId)
        ON DELETE CASCADE;
END;

IF OBJECT_ID('svc.ArticleFeedback', 'U') IS NULL
BEGIN
    CREATE TABLE svc.ArticleFeedback (
        ArticleFeedbackId  BIGINT        IDENTITY(1,1) NOT NULL,
        KnowledgeArticleId BIGINT        NOT NULL,
        SubmittedByUserId  INT           NULL,
        Rating             TINYINT       NOT NULL,
        Comments           NVARCHAR(MAX) NULL,
        SubmittedUtc       DATETIME2     NOT NULL,
        CONSTRAINT PK_ArticleFeedback PRIMARY KEY CLUSTERED (ArticleFeedbackId)
    );

    ALTER TABLE svc.ArticleFeedback
        ADD CONSTRAINT FK_ArticleFeedback_Article
        FOREIGN KEY (KnowledgeArticleId) REFERENCES svc.KnowledgeArticle(KnowledgeArticleId)
        ON DELETE CASCADE;

    ALTER TABLE svc.ArticleFeedback
        ADD CONSTRAINT FK_ArticleFeedback_User
        FOREIGN KEY (SubmittedByUserId) REFERENCES svc.[User](UserId)
        ON DELETE SET NULL;
END;

IF OBJECT_ID('svc.SlaBreach', 'U') IS NULL
BEGIN
    CREATE TABLE svc.SlaBreach (
        SlaBreachId BIGINT        IDENTITY(1,1) NOT NULL,
        SlaId       INT           NOT NULL,
        TicketId    BIGINT        NOT NULL,
        BreachType  NVARCHAR(50)  NOT NULL,
        TargetUtc   DATETIME2     NOT NULL,
        OccurredUtc DATETIME2     NULL,
        NotifiedUtc DATETIME2     NULL,
        ResolvedUtc DATETIME2     NULL,
        CONSTRAINT PK_SlaBreach PRIMARY KEY CLUSTERED (SlaBreachId)
    );

    ALTER TABLE svc.SlaBreach
        ADD CONSTRAINT FK_SlaBreach_Sla
        FOREIGN KEY (SlaId) REFERENCES svc.SLA(SlaId)
        ON DELETE CASCADE;

    ALTER TABLE svc.SlaBreach
        ADD CONSTRAINT FK_SlaBreach_Ticket
        FOREIGN KEY (TicketId) REFERENCES svc.Ticket(TicketId)
        ON DELETE CASCADE;
END;

IF OBJECT_ID('svc.SlaAudit', 'U') IS NULL
BEGIN
    CREATE TABLE svc.SlaAudit (
        SlaAuditId BIGINT         IDENTITY(1,1) NOT NULL,
        SlaId      INT            NOT NULL,
        ChangeType NVARCHAR(100)  NOT NULL,
        Notes      NVARCHAR(1000) NULL,
        CreatedUtc DATETIME2      NOT NULL,
        CONSTRAINT PK_SlaAudit PRIMARY KEY CLUSTERED (SlaAuditId)
    );

    ALTER TABLE svc.SlaAudit
        ADD CONSTRAINT FK_SlaAudit_Sla
        FOREIGN KEY (SlaId) REFERENCES svc.SLA(SlaId)
        ON DELETE CASCADE;
END;

/* -----------------------------------------------------------------------
   ops / perf schema tables
   --------------------------------------------------------------------- */
IF OBJECT_ID('ops.Commands', 'U') IS NULL
BEGIN
    CREATE TABLE ops.Commands (
        AgentCommandId BIGINT         IDENTITY(1,1) NOT NULL,
        KartId         BIGINT         NOT NULL,
        CommandType    NVARCHAR(100)  NOT NULL,
        Payload        NVARCHAR(MAX)  NOT NULL,
        Status         NVARCHAR(50)   NOT NULL DEFAULT 'Pending',
        CreatedUtc     DATETIME2      NOT NULL,
        StartedUtc     DATETIME2      NULL,
        CompletedUtc   DATETIME2      NULL,
        ResultJson     NVARCHAR(MAX)  NULL,
        FailureReason  NVARCHAR(1000) NULL,
        IssuedByUserId INT            NULL,
        LeaseToken     UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
        RetryCount     INT            NOT NULL DEFAULT 0,
        MaxRetryCount  INT            NOT NULL DEFAULT 3,
        CONSTRAINT PK_Commands PRIMARY KEY CLUSTERED (AgentCommandId)
    );
END;

IF OBJECT_ID('ops.AgentLogs', 'U') IS NULL
BEGIN
    CREATE TABLE ops.AgentLogs (
        LogId        BIGINT         IDENTITY(1,1) NOT NULL,
        KartId       BIGINT         NOT NULL,
        Level        NVARCHAR(50)   NOT NULL,
        Message      NVARCHAR(MAX)  NULL,
        TimestampUtc DATETIME2      NOT NULL,
        Machine      NVARCHAR(200)  NULL,
        Source       NVARCHAR(200)  NULL,
        Process      NVARCHAR(200)  NULL,
        ThreadId     INT            NULL,
        Exception    NVARCHAR(MAX)  NULL,
        Properties   NVARCHAR(MAX)  NULL,
        CONSTRAINT PK_AgentLogs PRIMARY KEY CLUSTERED (LogId)
    );
END;

IF OBJECT_ID('ops.AgentLogsArchive', 'U') IS NULL
BEGIN
    CREATE TABLE ops.AgentLogsArchive (
        LogId        BIGINT        NOT NULL,
        KartId       BIGINT        NOT NULL,
        Level        NVARCHAR(50)  NOT NULL,
        Message      NVARCHAR(MAX) NULL,
        TimestampUtc DATETIME2     NOT NULL,
        Machine      NVARCHAR(200) NULL,
        Source       NVARCHAR(200) NULL,
        Process      NVARCHAR(200) NULL,
        ThreadId     INT           NULL,
        Exception    NVARCHAR(MAX) NULL,
        Properties   NVARCHAR(MAX) NULL,
        CONSTRAINT PK_AgentLogsArchive PRIMARY KEY CLUSTERED (LogId)
    );
END;

IF OBJECT_ID('ops.Heartbeatingest', 'U') IS NULL
BEGIN
    CREATE TABLE ops.Heartbeatingest (
        Id     BIGINT    IDENTITY(1,1) NOT NULL,
        KartId BIGINT    NOT NULL,
        TsUtc  DATETIME2 NOT NULL,
        CONSTRAINT PK_Heartbeatingest PRIMARY KEY CLUSTERED (Id)
    );
END;

IF OBJECT_ID('perf.PerfMetricIngest', 'U') IS NULL
BEGIN
    CREATE TABLE perf.PerfMetricIngest (
        Id         BIGINT        IDENTITY(1,1) NOT NULL,
        KartId     BIGINT        NOT NULL,
        MetricName NVARCHAR(100) NOT NULL,
        MetricValue DECIMAL(18,2) NOT NULL,
        TsUtc      DATETIME2     NOT NULL,
        CONSTRAINT PK_PerfMetricIngest PRIMARY KEY CLUSTERED (Id)
    );
END;

/* -----------------------------------------------------------------------
   Indices commonly required for performance
   --------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ticket_RequesterId' AND object_id = OBJECT_ID('svc.Ticket'))
    CREATE INDEX IX_Ticket_RequesterId ON svc.Ticket (RequesterId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ticket_AssignedUserId' AND object_id = OBJECT_ID('svc.Ticket'))
    CREATE INDEX IX_Ticket_AssignedUserId ON svc.Ticket (AssignedUserId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ticket_SlaId' AND object_id = OBJECT_ID('svc.Ticket'))
    CREATE INDEX IX_Ticket_SlaId ON svc.Ticket (SlaId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TicketHistory_TicketId' AND object_id = OBJECT_ID('svc.TicketHistory'))
    CREATE INDEX IX_TicketHistory_TicketId ON svc.TicketHistory (TicketId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Worklog_TicketId' AND object_id = OBJECT_ID('svc.Worklog'))
    CREATE INDEX IX_Worklog_TicketId ON svc.Worklog (TicketId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Worklog_UserId' AND object_id = OBJECT_ID('svc.Worklog'))
    CREATE INDEX IX_Worklog_UserId ON svc.Worklog (UserId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Attachment_TicketId' AND object_id = OBJECT_ID('svc.Attachment'))
    CREATE INDEX IX_Attachment_TicketId ON svc.Attachment (TicketId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ConfigurationItem_OwnerTeamId' AND object_id = OBJECT_ID('svc.ConfigurationItem'))
    CREATE INDEX IX_ConfigurationItem_OwnerTeamId ON svc.ConfigurationItem (OwnerTeamId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TicketCI_ConfigItemId' AND object_id = OBJECT_ID('svc.TicketCI'))
    CREATE INDEX IX_TicketCI_ConfigItemId ON svc.TicketCI (ConfigurationItemId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KnowledgeArticle_OwnerUserId' AND object_id = OBJECT_ID('svc.KnowledgeArticle'))
    CREATE INDEX IX_KnowledgeArticle_OwnerUserId ON svc.KnowledgeArticle (OwnerUserId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ArticleFeedback_ArticleId' AND object_id = OBJECT_ID('svc.ArticleFeedback'))
    CREATE INDEX IX_ArticleFeedback_ArticleId ON svc.ArticleFeedback (KnowledgeArticleId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SlaBreach_TicketId' AND object_id = OBJECT_ID('svc.SlaBreach'))
    CREATE INDEX IX_SlaBreach_TicketId ON svc.SlaBreach (TicketId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SlaAudit_SlaId' AND object_id = OBJECT_ID('svc.SlaAudit'))
    CREATE INDEX IX_SlaAudit_SlaId ON svc.SlaAudit (SlaId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Commands_KartId' AND object_id = OBJECT_ID('ops.Commands'))
    CREATE INDEX IX_Commands_KartId ON ops.Commands (KartId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AgentLogs_KartId' AND object_id = OBJECT_ID('ops.AgentLogs'))
    CREATE INDEX IX_AgentLogs_KartId ON ops.AgentLogs (KartId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Heartbeatingest_KartId' AND object_id = OBJECT_ID('ops.Heartbeatingest'))
    CREATE INDEX IX_Heartbeatingest_KartId ON ops.Heartbeatingest (KartId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PerfMetricIngest_KartId' AND object_id = OBJECT_ID('perf.PerfMetricIngest'))
    CREATE INDEX IX_PerfMetricIngest_KartId ON perf.PerfMetricIngest (KartId);

IF OBJECT_ID('ops.CleanupLog', 'U') IS NULL
BEGIN
    CREATE TABLE ops.CleanupLog (
        CleanupLogId    BIGINT        IDENTITY(1,1) NOT NULL,
        TaskName        NVARCHAR(200) NOT NULL,
        StartedUtc      DATETIME2     NOT NULL,
        CompletedUtc    DATETIME2     NOT NULL,
        RecordsAffected INT           NOT NULL,
        Status          NVARCHAR(50)  NOT NULL DEFAULT 'Success',
        Details         NVARCHAR(MAX) NULL,
        CONSTRAINT PK_CleanupLog PRIMARY KEY CLUSTERED (CleanupLogId)
    );
END;

PRINT 'Baseline schema verification complete.';


