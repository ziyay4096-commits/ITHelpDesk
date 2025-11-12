CREATE   PROCEDURE inv.sp_ApplyInventoryPayload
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

        IF @MbManufacturer IS NOT NULL OR @MbModel IS NOT NULL OR @MbSerial IS NOT N
