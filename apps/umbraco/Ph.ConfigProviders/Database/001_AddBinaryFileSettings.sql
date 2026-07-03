IF COL_LENGTH('dbo.hdAppSettings', 'ValueType') IS NULL
BEGIN
    ALTER TABLE dbo.hdAppSettings
        ADD ValueType nvarchar(16) NOT NULL CONSTRAINT DF_hdAppSettings_ValueType DEFAULT ('Text');
END
GO

IF COL_LENGTH('dbo.hdAppSettings', 'BinaryValue') IS NULL
BEGIN
    ALTER TABLE dbo.hdAppSettings
        ADD BinaryValue varbinary(max) NULL;
END
GO

IF COL_LENGTH('dbo.hdAppSettings', 'FileName') IS NULL
BEGIN
    ALTER TABLE dbo.hdAppSettings
        ADD FileName nvarchar(255) NULL;
END
GO

IF COL_LENGTH('dbo.hdAppSettings', 'ContentType') IS NULL
BEGIN
    ALTER TABLE dbo.hdAppSettings
        ADD ContentType nvarchar(255) NULL;
END
GO

IF COL_LENGTH('dbo.hdAppSettings', 'ContentLength') IS NULL
BEGIN
    ALTER TABLE dbo.hdAppSettings
        ADD ContentLength bigint NULL;
END
GO

IF COL_LENGTH('dbo.hdAppSettings', 'Sha256Hash') IS NULL
BEGIN
    ALTER TABLE dbo.hdAppSettings
        ADD Sha256Hash char(64) NULL;
END
GO

UPDATE dbo.hdAppSettings
SET ValueType = 'Text'
WHERE ValueType IS NULL;
GO
