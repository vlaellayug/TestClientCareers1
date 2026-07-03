-- Adds the WasFullRefresh column to hdImportLog.
-- Idempotent: safe to run multiple times.
--
-- The Umbraco migration in Ph.Import.Core/DatabaseTableComposer.cs applies the
-- same change automatically on startup. Use this script only for environments
-- where the migration runner cannot be relied on (manual restores, snapshots,
-- read-replica catch-up, etc.).
--
-- Tested against SQL Server. The default value of 0 means existing rows are
-- treated as partial-refresh runs, which is the conservative reading for
-- historical entries that pre-date the summary-skip optimisation.

IF NOT EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[dbo].[hdImportLog]')
      AND name = N'WasFullRefresh'
)
BEGIN
    ALTER TABLE [dbo].[hdImportLog]
        ADD [WasFullRefresh] BIT NOT NULL CONSTRAINT [DF_hdImportLog_WasFullRefresh] DEFAULT (0);
END
GO
