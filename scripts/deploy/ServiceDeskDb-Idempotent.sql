IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111091747_Baseline'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251111091747_Baseline', N'9.0.10');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111102402_TicketWorkflowEnhancements'
)
BEGIN
    ALTER TABLE [svc].[Ticket] ADD [FirstResponseUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111102402_TicketWorkflowEnhancements'
)
BEGIN
    ALTER TABLE [svc].[Ticket] ADD [PendingReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111102402_TicketWorkflowEnhancements'
)
BEGIN
    ALTER TABLE [svc].[Ticket] ADD [ResolutionSummary] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111102402_TicketWorkflowEnhancements'
)
BEGIN
    ALTER TABLE [svc].[Ticket] ADD [ResolvedUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111102402_TicketWorkflowEnhancements'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251111102402_TicketWorkflowEnhancements', N'9.0.10');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111104609_AgentCommandRetries'
)
BEGIN
    ALTER TABLE [ops].[Commands] ADD [MaxRetryCount] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111104609_AgentCommandRetries'
)
BEGIN
    ALTER TABLE [ops].[Commands] ADD [RetryCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111104609_AgentCommandRetries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251111104609_AgentCommandRetries', N'9.0.10');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    IF SCHEMA_ID(N'core') IS NULL EXEC(N'CREATE SCHEMA [core];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE TABLE [core].[AgentPolicy] (
        [AgentPolicyId] bigint NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        [Description] nvarchar(400) NULL,
        [HeartbeatIntervalSeconds] int NOT NULL DEFAULT 300,
        [PerformanceIntervalSeconds] int NOT NULL DEFAULT 60,
        [InventoryIntervalMinutes] int NOT NULL DEFAULT 60,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [ConfigurationJson] nvarchar(max) NULL,
        [CreatedUtc] datetime2 NOT NULL,
        [UpdatedUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AgentPolicy] PRIMARY KEY ([AgentPolicyId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE TABLE [ops].[CleanupLog] (
        [CleanupLogId] bigint NOT NULL IDENTITY,
        [TaskName] nvarchar(200) NOT NULL,
        [StartedUtc] datetime2 NOT NULL,
        [CompletedUtc] datetime2 NOT NULL,
        [RecordsAffected] int NOT NULL,
        [Status] nvarchar(50) NOT NULL DEFAULT N'Success',
        [Details] nvarchar(max) NULL,
        CONSTRAINT [PK_CleanupLog] PRIMARY KEY ([CleanupLogId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE TABLE [core].[Kartlar] (
        [KartId] bigint NOT NULL IDENTITY,
        [ExternalId] nvarchar(100) NULL,
        [Hostname] nvarchar(200) NOT NULL,
        [MachineName] nvarchar(200) NULL,
        [OperatingSystem] nvarchar(200) NULL,
        [OsVersion] nvarchar(100) NULL,
        [Environment] nvarchar(100) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedUtc] datetime2 NOT NULL,
        [UpdatedUtc] datetime2 NOT NULL,
        [LastSeenUtc] datetime2 NULL,
        [AgentPolicyId] bigint NULL,
        CONSTRAINT [PK_Kartlar] PRIMARY KEY ([KartId]),
        CONSTRAINT [FK_Kartlar_AgentPolicy_AgentPolicyId] FOREIGN KEY ([AgentPolicyId]) REFERENCES [core].[AgentPolicy] ([AgentPolicyId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE TABLE [core].[AgentRuntime] (
        [AgentRuntimeId] bigint NOT NULL IDENTITY,
        [AgentDeviceId] bigint NOT NULL,
        [AgentVersion] nvarchar(100) NOT NULL,
        [OperatingUser] nvarchar(200) NULL,
        [IpAddress] nvarchar(100) NULL,
        [MacAddress] nvarchar(100) NULL,
        [PolicyVersion] nvarchar(50) NULL,
        [RegisteredUtc] datetime2 NOT NULL,
        [LastCheckInUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AgentRuntime] PRIMARY KEY ([AgentRuntimeId]),
        CONSTRAINT [FK_AgentRuntime_Kartlar_AgentDeviceId] FOREIGN KEY ([AgentDeviceId]) REFERENCES [core].[Kartlar] ([KartId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE TABLE [ops].[Alerts] (
        [AgentAlertId] bigint NOT NULL IDENTITY,
        [AgentDeviceId] bigint NOT NULL,
        [AlertType] nvarchar(100) NOT NULL,
        [Severity] nvarchar(50) NOT NULL DEFAULT N'Info',
        [MetricName] nvarchar(100) NULL,
        [MetricValue] decimal(18,2) NULL,
        [Threshold] decimal(18,2) NULL,
        [Message] nvarchar(1000) NOT NULL,
        [CreatedUtc] datetime2 NOT NULL,
        [ResolvedUtc] datetime2 NULL,
        [ResolutionNotes] nvarchar(1000) NULL,
        CONSTRAINT [PK_Alerts] PRIMARY KEY ([AgentAlertId]),
        CONSTRAINT [FK_Alerts_Kartlar_AgentDeviceId] FOREIGN KEY ([AgentDeviceId]) REFERENCES [core].[Kartlar] ([KartId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE INDEX [IX_Commands_KartId] ON [ops].[Commands] ([KartId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE INDEX [IX_AgentRuntime_AgentDeviceId] ON [core].[AgentRuntime] ([AgentDeviceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE INDEX [IX_Alerts_AgentDeviceId] ON [ops].[Alerts] ([AgentDeviceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    CREATE INDEX [IX_Kartlar_AgentPolicyId] ON [core].[Kartlar] ([AgentPolicyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    ALTER TABLE [ops].[Commands] ADD CONSTRAINT [FK_Commands_Kartlar_KartId] FOREIGN KEY ([KartId]) REFERENCES [core].[Kartlar] ([KartId]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251111133341_AgentCore'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251111133341_AgentCore', N'9.0.10');
END;

COMMIT;
GO

