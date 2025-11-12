CREATE OR ALTER PROCEDURE ops.usp_ArchiveAgentLogs
    @RetainDays INT = 30,
    @BatchSize  INT = 50000
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Cut DATETIME2(3) = DATEADD(DAY, -@RetainDays, SYSUTCDATETIME());

    WHILE 1 = 1
    BEGIN
        IF OBJECT_ID('tempdb..#LogsToArchive') IS NOT NULL DROP TABLE #LogsToArchive;
        CREATE TABLE #LogsToArchive (LogID BIGINT PRIMARY KEY);

        INSERT INTO #LogsToArchive (LogID)
        SELECT TOP (@BatchSize) LogID
        FROM ops.AgentLogs WITH (READPAST)
        WHERE TimestampUtc < @Cut
        ORDER BY TimestampUtc;

        IF @@ROWCOUNT = 0 BREAK;

        INSERT INTO ops.AgentLogsArchive
        (
            LogID,
            KartId,
            Level,
            Message,
            TimestampUtc,
            Machine,
            Source,
            Process,
            ThreadId,
            Exception,
            Properties
        )
        SELECT
            l.LogID,
            l.KartId,
            l.Level,
            l.Message,
            l.TimestampUtc,
            l.Machine,
            l.Source,
            l.Process,
            l.ThreadId,
            l.Exception,
            l.Properties
        FROM ops.AgentLogs AS l
        JOIN #LogsToArchive AS x ON l.LogID = x.LogID;

        DELETE l
        FROM ops.AgentLogs AS l
        JOIN #LogsToArchive AS x ON l.LogID = x.LogID;
    END
END
GO
