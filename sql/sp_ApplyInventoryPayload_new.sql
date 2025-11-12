CREATE OR ALTER PROCEDURE inv.sp_ApplyInventoryPayload
    @Payload NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @KartId BIGINT = TRY_CONVERT(BIGINT, JSON_VALUE(@Payload, '$.kartId'));
    IF @KartId IS NULL
    BEGIN
        THROW 50001, 'sp_ApplyInventoryPayload: kartId eksik veya gecersiz.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM core.Kartlar WHERE KartID = @KartId)
    BEGIN
        THROW 50002, 'sp_ApplyInventoryPayload: kartId core.Kartlar tablosunda bulunmadi.', 1;
    END;

    DECLARE @UtcNow DATETIME2(3) = SYSUTCDATETIME();

    BEGIN TRY
        BEGIN TRAN;

        /* CPU */
        DECLARE @CpuBrand NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.cpu.brand'), JSON_VALUE(@Payload, '$.cpu.brand'));
        DECLARE @CpuModel NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.cpu.model'), JSON_VALUE(@Payload, '$.cpu.model'));
        DECLARE @CpuCores INT = TRY_CONVERT(INT, COALESCE(JSON_VALUE(@Payload, '$.hardware.cpu.cores'), JSON_VALUE(@Payload, '$.cpu.cores')));
        DECLARE @CpuThreads INT = TRY_CONVERT(INT, COALESCE(JSON_VALUE(@Payload, '$.hardware.cpu.threads'), JSON_VALUE(@Payload, '$.cpu.threads')));
        DECLARE @CpuBase INT = TRY_CONVERT(INT, COALESCE(JSON_VALUE(@Payload, '$.hardware.cpu.baseClockMHz'), JSON_VALUE(@Payload, '$.cpu.baseClockMHz')));
        DECLARE @CpuMax INT = TRY_CONVERT(INT, COALESCE(JSON_VALUE(@Payload, '$.hardware.cpu.maxClockMHz'), JSON_VALUE(@Payload, '$.cpu.maxClockMHz')));

        IF @CpuBrand IS NOT NULL OR @CpuModel IS NOT NULL OR @CpuCores IS NOT NULL OR @CpuThreads IS NOT NULL
        BEGIN
            DECLARE @CpuHash VARBINARY(32) = HASHBYTES('SHA2_256', CONCAT_WS('|', COALESCE(@CpuBrand,''), COALESCE(@CpuModel,''), COALESCE(CONVERT(NVARCHAR(20),@CpuCores),''), COALESCE(CONVERT(NVARCHAR(20),@CpuThreads),''), COALESCE(CONVERT(NVARCHAR(20),@CpuBase),''), COALESCE(CONVERT(NVARCHAR(20),@CpuMax),'')));

            IF EXISTS (SELECT 1 FROM inv.CPU WHERE KartId = @KartId)
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM inv.CPU WHERE KartId = @KartId AND RowHash = @CpuHash)
                BEGIN
                    UPDATE inv.CPU
                    SET Brand = @CpuBrand,
                        Model = @CpuModel,
                        Cores = @CpuCores,
                        Threads = @CpuThreads,
                        BaseClockMHz = @CpuBase,
                        MaxClockMHz = @CpuMax,
                        RowHash = @CpuHash,
                        UpdatedUtc = @UtcNow
                    WHERE KartId = @KartId;
                END
                ELSE
                BEGIN
                    UPDATE inv.CPU SET UpdatedUtc = @UtcNow WHERE KartId = @KartId;
                END
            END
            ELSE
            BEGIN
                INSERT INTO inv.CPU (KartId, Brand, Model, Cores, Threads, BaseClockMHz, MaxClockMHz, RowHash, UpdatedUtc)
                VALUES (@KartId, @CpuBrand, @CpuModel, @CpuCores, @CpuThreads, @CpuBase, @CpuMax, @CpuHash, @UtcNow);
            END
        END

        /* Motherboard */
        DECLARE @MbManufacturer NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.motherboard.manufacturer'), JSON_VALUE(@Payload, '$.motherboard.manufacturer'));
        DECLARE @MbModel NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.motherboard.model'), JSON_VALUE(@Payload, '$.motherboard.model'));
        DECLARE @MbSerial NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.motherboard.serialNumber'), JSON_VALUE(@Payload, '$.motherboard.serialNumber'));
        DECLARE @MbBiosVer NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.motherboard.biosVersion'), JSON_VALUE(@Payload, '$.motherboard.biosVersion'));
        DECLARE @MbBiosDate DATETIME2(3) = TRY_CONVERT(DATETIME2(3), COALESCE(JSON_VALUE(@Payload, '$.hardware.motherboard.biosDate'), JSON_VALUE(@Payload, '$.motherboard.biosDate')));

        IF @MbManufacturer IS NOT NULL OR @MbModel IS NOT NULL OR @MbSerial IS NOT NULL
        BEGIN
            DECLARE @MbHash VARBINARY(32) = HASHBYTES('SHA2_256', CONCAT_WS('|', COALESCE(@MbManufacturer,''), COALESCE(@MbModel,''), COALESCE(@MbSerial,''), COALESCE(@MbBiosVer,''), COALESCE(CONVERT(NVARCHAR(30),@MbBiosDate,126),'')));

            IF EXISTS (SELECT 1 FROM inv.Motherboard WHERE KartId = @KartId)
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM inv.Motherboard WHERE KartId = @KartId AND RowHash = @MbHash)
                BEGIN
                    UPDATE inv.Motherboard
                    SET Manufacturer = @MbManufacturer,
                        Model = @MbModel,
                        SerialNumber = @MbSerial,
                        BiosVersion = @MbBiosVer,
                        BiosDate = @MbBiosDate,
                        RowHash = @MbHash,
                        UpdatedUtc = @UtcNow
                    WHERE KartId = @KartId;
                END
                ELSE
                BEGIN
                    UPDATE inv.Motherboard SET UpdatedUtc = @UtcNow WHERE KartId = @KartId;
                END
            END
            ELSE
            BEGIN
                INSERT INTO inv.Motherboard (KartId, Manufacturer, Model, SerialNumber, BiosVersion, BiosDate, RowHash, UpdatedUtc)
                VALUES (@KartId, @MbManufacturer, @MbModel, @MbSerial, @MbBiosVer, @MbBiosDate, @MbHash, @UtcNow);
            END
        END

        /* Operating System */
        DECLARE @OsName NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.os.name'), JSON_VALUE(@Payload, '$.os.name'));
        DECLARE @OsVersion NVARCHAR(200) = COALESCE(JSON_VALUE(@Payload, '$.hardware.os.version'), JSON_VALUE(@Payload, '$.os.version'));
        DECLARE @OsBuild NVARCHAR(100) = COALESCE(JSON_VALUE(@Payload, '$.hardware.os.build'), JSON_VALUE(@Payload, '$.os.build'));
        DECLARE @OsKernel NVARCHAR(100) = COALESCE(JSON_VALUE(@Payload, '$.hardware.os.kernel'), JSON_VALUE(@Payload, '$.os.kernel'));
        DECLARE @OsArch NVARCHAR(50) = COALESCE(JSON_VALUE(@Payload, '$.hardware.os.architecture'), JSON_VALUE(@Payload, '$.os.architecture'));

        IF @OsName IS NOT NULL
        BEGIN
            DECLARE @OsHash VARBINARY(32) = HASHBYTES('SHA2_256', CONCAT_WS('|', COALESCE(@OsName,''), COALESCE(@OsVersion,''), COALESCE(@OsBuild,''), COALESCE(@OsKernel,''), COALESCE(@OsArch,'')));

            IF EXISTS (SELECT 1 FROM inv.OS WHERE KartId = @KartId)
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM inv.OS WHERE KartId = @KartId AND RowHash = @OsHash)
                BEGIN
                    UPDATE inv.OS
                    SET Name = @OsName,
                        Version = @OsVersion,
                        Build = @OsBuild,
                        Kernel = @OsKernel,
                        Architecture = @OsArch,
                        RowHash = @OsHash
                    WHERE KartId = @KartId;
                END
            END
            ELSE
            BEGIN
                INSERT INTO inv.OS (KartId, Name, Version, Build, Kernel, Architecture, RowHash)
                VALUES (@KartId, @OsName, @OsVersion, @OsBuild, @OsKernel, @OsArch, @OsHash);
            END
        END

        /* RAM Modules */
        DECLARE @RamJson NVARCHAR(MAX) = COALESCE(JSON_QUERY(@Payload, '$.hardware.ramModules'), JSON_QUERY(@Payload, '$.ramModules'));
        IF @RamJson IS NOT NULL
        BEGIN
            DECLARE @Ram TABLE (
                Slot NVARCHAR(50) NOT NULL,
                SerialNumber NVARCHAR(100) NULL,
                Brand NVARCHAR(100) NULL,
                DdrGen NVARCHAR(50) NULL,
                SpeedMHz INT NULL,
                CapacityGB BIGINT NULL,
                RowHash VARBINARY(32) NULL
            );

            INSERT INTO @Ram (Slot, SerialNumber, Brand, DdrGen, SpeedMHz, CapacityGB, RowHash)
            SELECT
                JSON_VALUE(j.value, '$.slot'),
                JSON_VALUE(j.value, '$.serialNumber'),
                JSON_VALUE(j.value, '$.brand'),
                JSON_VALUE(j.value, '$.ddrGen'),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.speedMHz')),
                TRY_CONVERT(BIGINT, JSON_VALUE(j.value, '$.capacityGB')),
                HASHBYTES('SHA2_256', CONCAT_WS('|',
                    COALESCE(JSON_VALUE(j.value, '$.slot'),''),
                    COALESCE(JSON_VALUE(j.value, '$.serialNumber'),''),
                    COALESCE(JSON_VALUE(j.value, '$.brand'),''),
                    COALESCE(JSON_VALUE(j.value, '$.ddrGen'),''),
                    COALESCE(JSON_VALUE(j.value, '$.speedMHz'),''),
                    COALESCE(JSON_VALUE(j.value, '$.capacityGB'),'')))
            FROM OPENJSON(@RamJson) AS j;

            MERGE inv.RAM AS tgt
            USING (
                SELECT @KartId AS KartId, Slot, SerialNumber, Brand, DdrGen, SpeedMHz, CapacityGB, RowHash
                FROM @Ram
            ) AS src
            ON tgt.KartId = src.KartId AND ISNULL(tgt.Slot,'') = ISNULL(src.Slot,'')
            WHEN MATCHED AND ISNULL(tgt.RowHash, 0x0) <> ISNULL(src.RowHash, 0x0) THEN
                UPDATE SET SerialNumber = src.SerialNumber,
                           Brand = src.Brand,
                           DdrGen = src.DdrGen,
                           SpeedMHz = src.SpeedMHz,
                           CapacityGB = src.CapacityGB,
                           RowHash = src.RowHash
            WHEN NOT MATCHED THEN
                INSERT (KartId, Slot, SerialNumber, Brand, DdrGen, SpeedMHz, CapacityGB, RowHash)
                VALUES (src.KartId, src.Slot, src.SerialNumber, src.Brand, src.DdrGen, src.SpeedMHz, src.CapacityGB, src.RowHash)
            WHEN NOT MATCHED BY SOURCE AND tgt.KartId = @KartId THEN
                DELETE;
        END

        /* Disks */
        DECLARE @DiskJson NVARCHAR(MAX) = COALESCE(JSON_QUERY(@Payload, '$.hardware.disks'), JSON_QUERY(@Payload, '$.disks'));
        IF @DiskJson IS NOT NULL
        BEGIN
            DECLARE @Disks TABLE (
                SerialKey NVARCHAR(200) NOT NULL,
                SerialNumber NVARCHAR(200) NULL,
                Brand NVARCHAR(200) NULL,
                Model NVARCHAR(200) NULL,
                Type NVARCHAR(50) NULL,
                Interface NVARCHAR(50) NULL,
                TotalGB DECIMAL(18,2) NULL,
                FreeGB DECIMAL(18,2) NULL,
                SmartHealth BIT NULL,
                SpeedMBps DECIMAL(18,2) NULL,
                RowHash VARBINARY(32) NULL
            );

            INSERT INTO @Disks (SerialKey, SerialNumber, Brand, Model, Type, Interface, TotalGB, FreeGB, SmartHealth, SpeedMBps, RowHash)
            SELECT
                COALESCE(JSON_VALUE(j.value, '$.serialNumber'), '__NO_SERIAL__' + COALESCE(JSON_VALUE(j.value, '$.model'),'')),
                JSON_VALUE(j.value, '$.serialNumber'),
                JSON_VALUE(j.value, '$.brand'),
                JSON_VALUE(j.value, '$.model'),
                JSON_VALUE(j.value, '$.type'),
                JSON_VALUE(j.value, '$.interface'),
                TRY_CONVERT(DECIMAL(18,2), JSON_VALUE(j.value, '$.totalGB')),
                TRY_CONVERT(DECIMAL(18,2), JSON_VALUE(j.value, '$.freeGB')),
                TRY_CONVERT(BIT, JSON_VALUE(j.value, '$.smartHealth')),
                TRY_CONVERT(DECIMAL(18,2), JSON_VALUE(j.value, '$.speedMBps')),
                HASHBYTES('SHA2_256', CONCAT_WS('|',
                    COALESCE(JSON_VALUE(j.value, '$.serialNumber'),''),
                    COALESCE(JSON_VALUE(j.value, '$.brand'),''),
                    COALESCE(JSON_VALUE(j.value, '$.model'),''),
                    COALESCE(JSON_VALUE(j.value, '$.type'),''),
                    COALESCE(JSON_VALUE(j.value, '$.interface'),''),
                    COALESCE(JSON_VALUE(j.value, '$.totalGB'),''),
                    COALESCE(JSON_VALUE(j.value, '$.freeGB'),''),
                    COALESCE(JSON_VALUE(j.value, '$.smartHealth'),''),
                    COALESCE(JSON_VALUE(j.value, '$.speedMBps'),'')))
            FROM OPENJSON(@DiskJson) AS j;

            MERGE inv.Disk AS tgt
            USING (
                SELECT @KartId AS KartId, SerialKey, SerialNumber, Brand, Model, Type, Interface, TotalGB, FreeGB, SmartHealth, SpeedMBps, RowHash
                FROM @Disks
            ) AS src
            ON tgt.KartId = src.KartId AND COALESCE(tgt.SerialNumber, '__NO_SERIAL__' + ISNULL(tgt.Model,'')) = src.SerialKey
            WHEN MATCHED AND ISNULL(tgt.RowHash, 0x0) <> ISNULL(src.RowHash, 0x0) THEN
                UPDATE SET SerialNumber = src.SerialNumber,
                           Brand = src.Brand,
                           Model = src.Model,
                           Type = src.Type,
                           Interface = src.Interface,
                           TotalGB = src.TotalGB,
                           FreeGB = src.FreeGB,
                           SmartHealth = src.SmartHealth,
                           SpeedMBps = src.SpeedMBps,
                           RowHash = src.RowHash
            WHEN NOT MATCHED THEN
                INSERT (KartId, SerialNumber, Brand, Model, Type, Interface, TotalGB, FreeGB, SmartHealth, RowHash, SpeedMBps)
                VALUES (src.KartId, src.SerialNumber, src.Brand, src.Model, src.Type, src.Interface, src.TotalGB, src.FreeGB, src.SmartHealth, src.RowHash, src.SpeedMBps)
            WHEN NOT MATCHED BY SOURCE AND tgt.KartId = @KartId THEN
                DELETE;
        END

        /* GPUs */
        DECLARE @GpuJson NVARCHAR(MAX) = COALESCE(JSON_QUERY(@Payload, '$.hardware.gpus'), JSON_QUERY(@Payload, '$.gpus'));
        IF @GpuJson IS NOT NULL
        BEGIN
            DECLARE @Gpus TABLE (
                SerialKey NVARCHAR(200) NOT NULL,
                SerialNumber NVARCHAR(200) NULL,
                Brand NVARCHAR(200) NULL,
                Model NVARCHAR(200) NULL,
                VramGB INT NULL,
                DriverVersion NVARCHAR(200) NULL,
                RowHash VARBINARY(32) NULL
            );

            INSERT INTO @Gpus (SerialKey, SerialNumber, Brand, Model, VramGB, DriverVersion, RowHash)
            SELECT
                COALESCE(JSON_VALUE(j.value, '$.serialNumber'), '__NO_SERIAL__' + COALESCE(JSON_VALUE(j.value, '$.model'),'')),
                JSON_VALUE(j.value, '$.serialNumber'),
                JSON_VALUE(j.value, '$.brand'),
                JSON_VALUE(j.value, '$.model'),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.vramGB')),
                JSON_VALUE(j.value, '$.driverVersion'),
                HASHBYTES('SHA2_256', CONCAT_WS('|',
                    COALESCE(JSON_VALUE(j.value, '$.serialNumber'),''),
                    COALESCE(JSON_VALUE(j.value, '$.brand'),''),
                    COALESCE(JSON_VALUE(j.value, '$.model'),''),
                    COALESCE(JSON_VALUE(j.value, '$.vramGB'),''),
                    COALESCE(JSON_VALUE(j.value, '$.driverVersion'),'')))
            FROM OPENJSON(@GpuJson) AS j;

            MERGE inv.GPU AS tgt
            USING (
                SELECT @KartId AS KartId, SerialKey, SerialNumber, Brand, Model, VramGB, DriverVersion, RowHash
                FROM @Gpus
            ) AS src
            ON tgt.KartId = src.KartId AND COALESCE(tgt.SerialNumber, '__NO_SERIAL__' + ISNULL(tgt.Model,'')) = src.SerialKey
            WHEN MATCHED AND ISNULL(tgt.RowHash, 0x0) <> ISNULL(src.RowHash, 0x0) THEN
                UPDATE SET SerialNumber = src.SerialNumber,
                           Brand = src.Brand,
                           Model = src.Model,
                           VramGB = src.VramGB,
                           DriverVersion = src.DriverVersion,
                           RowHash = src.RowHash
            WHEN NOT MATCHED THEN
                INSERT (KartId, SerialNumber, Brand, Model, VramGB, DriverVersion, RowHash)
                VALUES (src.KartId, src.SerialNumber, src.Brand, src.Model, src.VramGB, src.DriverVersion, src.RowHash)
            WHEN NOT MATCHED BY SOURCE AND tgt.KartId = @KartId THEN
                DELETE;
        END

        /* NICs */
        DECLARE @NicJson NVARCHAR(MAX) = COALESCE(JSON_QUERY(@Payload, '$.hardware.nics'), JSON_QUERY(@Payload, '$.nics'));
        IF @NicJson IS NOT NULL
        BEGIN
            DECLARE @Nics TABLE (
                Mac NVARCHAR(50) NOT NULL,
                Name NVARCHAR(200) NULL,
                IPv4 NVARCHAR(100) NULL,
                IPv6 NVARCHAR(200) NULL,
                SpeedMbps INT NULL,
                LinkSpeedMbps INT NULL,
                RowHash VARBINARY(32) NULL
            );

            INSERT INTO @Nics (Mac, Name, IPv4, IPv6, SpeedMbps, LinkSpeedMbps, RowHash)
            SELECT
                JSON_VALUE(j.value, '$.mac'),
                JSON_VALUE(j.value, '$.name'),
                JSON_VALUE(j.value, '$.ipv4'),
                JSON_VALUE(j.value, '$.ipv6'),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.speedMbps')),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.linkSpeedMbps')),
                HASHBYTES('SHA2_256', CONCAT_WS('|',
                    COALESCE(JSON_VALUE(j.value, '$.mac'),''),
                    COALESCE(JSON_VALUE(j.value, '$.name'),''),
                    COALESCE(JSON_VALUE(j.value, '$.ipv4'),''),
                    COALESCE(JSON_VALUE(j.value, '$.ipv6'),''),
                    COALESCE(JSON_VALUE(j.value, '$.speedMbps'),''),
                    COALESCE(JSON_VALUE(j.value, '$.linkSpeedMbps'),'')))
            FROM OPENJSON(@NicJson) AS j
            WHERE JSON_VALUE(j.value, '$.mac') IS NOT NULL;

            UPDATE inv.NIC
            SET IsCurrent = 0,
                ValidToUtc = @UtcNow
            WHERE KartID = @KartId AND IsCurrent = 1;

            INSERT INTO inv.NIC
            (KartID, Name, MAC, IPv4, IPv6, SpeedMbps, RowHash, ValidFromUtc, ValidToUtc, IsCurrent, LinkSpeedMbps)
            SELECT
                @KartId,
                Name,
                Mac,
                IPv4,
                IPv6,
                SpeedMbps,
                RowHash,
                @UtcNow,
                '9999-12-31T23:59:59.997',
                1,
                LinkSpeedMbps
            FROM @Nics;
        END

        /* Software inventory */
        DECLARE @SoftwareJson NVARCHAR(MAX) = COALESCE(JSON_QUERY(@Payload, '$.hardware.software'), JSON_QUERY(@Payload, '$.software'), JSON_QUERY(@Payload, '$.applications'));
        IF @SoftwareJson IS NOT NULL
        BEGIN
            DECLARE @Software TABLE
            (
                Name NVARCHAR(255) NOT NULL,
                Version NVARCHAR(100) NULL,
                Vendor NVARCHAR(150) NULL,
                InstallDate DATE NULL,
                RowHash VARBINARY(32) NOT NULL
            );

            INSERT INTO @Software (Name, Version, Vendor, InstallDate, RowHash)
            SELECT
                JSON_VALUE(j.value, '$.name'),
                JSON_VALUE(j.value, '$.version'),
                JSON_VALUE(j.value, '$.vendor'),
                TRY_CONVERT(DATE, JSON_VALUE(j.value, '$.installDate')),
                HASHBYTES('SHA2_256', CONCAT_WS('|',
                    COALESCE(JSON_VALUE(j.value, '$.name'),''),
                    COALESCE(JSON_VALUE(j.value, '$.version'),''),
                    COALESCE(JSON_VALUE(j.value, '$.vendor'),''),
                    COALESCE(JSON_VALUE(j.value, '$.installDate'),'')))
            FROM OPENJSON(@SoftwareJson) AS j
            WHERE JSON_VALUE(j.value, '$.name') IS NOT NULL;

            MERGE inv.Software AS tgt
            USING (
                SELECT @KartId AS KartId, Name, Version, Vendor, InstallDate, RowHash
                FROM @Software
            ) AS src
            ON tgt.KartId = src.KartId AND tgt.RowHash = src.RowHash
            WHEN MATCHED THEN
                UPDATE SET Name = src.Name,
                           Version = src.Version,
                           Vendor = src.Vendor,
                           InstallDate = src.InstallDate,
                           IsInstalled = 1,
                           UpdatedUtc = @UtcNow
            WHEN NOT MATCHED THEN
                INSERT (KartId, Name, Version, Vendor, InstallDate, RowHash, UpdatedUtc, CreatedUtc, IsInstalled)
                VALUES (src.KartId, src.Name, src.Version, src.Vendor, src.InstallDate, src.RowHash, @UtcNow, @UtcNow, 1)
            WHEN NOT MATCHED BY SOURCE AND tgt.KartId = @KartId AND tgt.IsInstalled = 1 THEN
                UPDATE SET IsInstalled = 0, UpdatedUtc = @UtcNow;
        END

        /* Process snapshot */
        DECLARE @ProcessJson NVARCHAR(MAX) = COALESCE(JSON_QUERY(@Payload, '$.runtime.processes'), JSON_QUERY(@Payload, '$.processes'));
        IF @ProcessJson IS NOT NULL
        BEGIN
            DECLARE @ProcessSnapshotUtc DATETIME2(3) = TRY_CONVERT(DATETIME2(3), JSON_VALUE(@Payload, '$.runtime.processSnapshotUtc'));
            IF @ProcessSnapshotUtc IS NULL SET @ProcessSnapshotUtc = @UtcNow;

            DECLARE @Processes TABLE
            (
                ProcessName NVARCHAR(255) NOT NULL,
                WindowsProcessId INT NULL,
                CpuUsagePct DECIMAL(9,4) NULL,
                RamUsageMB DECIMAL(18,4) NULL,
                RamUsagePct DECIMAL(9,4) NULL,
                WorkingSetMB DECIMAL(18,4) NULL,
                ThreadCount INT NULL,
                HandleCount INT NULL,
                StartTime DATETIME2(3) NULL,
                UserName NVARCHAR(255) NULL,
                ExecutablePath NVARCHAR(4000) NULL,
                CommandLine NVARCHAR(4000) NULL,
                TsUtc DATETIME2(3) NOT NULL,
                RowHash VARBINARY(32) NOT NULL
            );

            INSERT INTO @Processes
            (
                ProcessName,
                WindowsProcessId,
                CpuUsagePct,
                RamUsageMB,
                RamUsagePct,
                WorkingSetMB,
                ThreadCount,
                HandleCount,
                StartTime,
                UserName,
                ExecutablePath,
                CommandLine,
                TsUtc,
                RowHash
            )
            SELECT
                JSON_VALUE(j.value, '$.name'),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.pid')),
                TRY_CONVERT(DECIMAL(9,4), JSON_VALUE(j.value, '$.cpuPercent')),
                TRY_CONVERT(DECIMAL(18,4), JSON_VALUE(j.value, '$.ramMB')),
                TRY_CONVERT(DECIMAL(9,4), JSON_VALUE(j.value, '$.ramPercent')),
                TRY_CONVERT(DECIMAL(18,4), JSON_VALUE(j.value, '$.workingSetMB')),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.threadCount')),
                TRY_CONVERT(INT, JSON_VALUE(j.value, '$.handleCount')),
                TRY_CONVERT(DATETIME2(3), JSON_VALUE(j.value, '$.startTime')),
                JSON_VALUE(j.value, '$.userName'),
                JSON_VALUE(j.value, '$.executablePath'),
                JSON_VALUE(j.value, '$.commandLine'),
                COALESCE(TRY_CONVERT(DATETIME2(3), JSON_VALUE(j.value, '$.tsUtc')), @ProcessSnapshotUtc),
                HASHBYTES('SHA2_256', CONCAT_WS('|',
                    COALESCE(JSON_VALUE(j.value, '$.name'),''),
                    COALESCE(JSON_VALUE(j.value, '$.pid'),''),
                    COALESCE(JSON_VALUE(j.value, '$.userName'),''),
                    COALESCE(JSON_VALUE(j.value, '$.executablePath'),''),
                    COALESCE(JSON_VALUE(j.value, '$.commandLine'),'')))
            FROM OPENJSON(@ProcessJson) AS j
            WHERE JSON_VALUE(j.value, '$.name') IS NOT NULL;

            DELETE FROM inv.Process WHERE KartId = @KartId;

            INSERT INTO inv.Process
            (
                KartId,
                ProcessName,
                WindowsProcessId,
                CpuUsagePct,
                RamUsageMB,
                RamUsagePct,
                WorkingSetMB,
                ThreadCount,
                HandleCount,
                StartTime,
                UserName,
                ExecutablePath,
                CommandLine,
                TsUtc,
                RowHash
            )
            SELECT
                @KartId,
                ProcessName,
                WindowsProcessId,
                CpuUsagePct,
                RamUsageMB,
                RamUsagePct,
                WorkingSetMB,
                ThreadCount,
                HandleCount,
                StartTime,
                UserName,
                ExecutablePath,
                CommandLine,
                TsUtc,
                RowHash
            FROM @Processes;

            INSERT INTO inv.ProcessHistory
            (
                KartId,
                ProcessName,
                ProcessId,
                CpuUsagePct,
                RamUsageMB,
                RamUsagePct,
                WorkingSetMB,
                ThreadCount,
                HandleCount,
                TsUtc
            )
            SELECT
                @KartId,
                ProcessName,
                WindowsProcessId,
                CpuUsagePct,
                RamUsageMB,
                RamUsagePct,
                WorkingSetMB,
                ThreadCount,
                HandleCount,
                TsUtc
            FROM @Processes;
        END

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrSeverity INT = ERROR_SEVERITY();
        DECLARE @ErrState INT = ERROR_STATE();
        RAISERROR('sp_ApplyInventoryPayload failed: %s', @ErrSeverity, @ErrState, @ErrMsg);
    END CATCH
END
GO
