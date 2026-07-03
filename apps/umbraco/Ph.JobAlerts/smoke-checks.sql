-- =============================================================================
-- Ph.JobAlerts — local smoke checks
-- =============================================================================
-- Run these against your local DB while testing the cycle (see README.md →
-- "Testing the cycle safely"). They're grouped by what you're trying to verify;
-- run the section you need, not the whole file.
--
-- Status enum (JobAlertPendingSend.Status):
--   0 = Pending     1 = InFlight     2 = Sent     3 = Failed     4 = Dead
-- =============================================================================


-- -----------------------------------------------------------------------------
-- 0. Pre-flight: do I have any data to test against?
-- -----------------------------------------------------------------------------

-- All active subscriptions (these are what the cycle will enumerate)
SELECT Id, Email, Active, Culture, Query, CreateDate, LastSendDate, EmailsSent, FailedCount
FROM JobAlert
WHERE Active = 1
ORDER BY CreateDate DESC;

-- If zero rows: either sign up via the UI and confirm the verification email,
-- or insert a test row directly:
--
--   INSERT INTO JobAlert (Id, Email, Culture, CreateDate, Query, Active, EmailsSent, FailedCount)
--   VALUES (NEWID(), 'dan.booth@happydance.love', 'en-US', GETUTCDATE(), '?search=manager', 1, 0, 0);
--
-- Make sure the email matches your RecipientAllowlist pattern, or it'll be
-- marked Dead with "Recipient not on allowlist".


-- -----------------------------------------------------------------------------
-- 1. Schema sanity check — confirm migrations ran
-- -----------------------------------------------------------------------------

-- The queue table should exist with the unique idempotency index.
SELECT i.name AS IndexName, i.is_unique, c.name AS ColumnName, ic.key_ordinal
FROM sys.indexes i
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns c        ON c.object_id  = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = OBJECT_ID('JobAlertPendingSend')
ORDER BY i.name, ic.key_ordinal;

-- Expect to see:
--   IX_JobAlertPendingSend_Subscription_Bucket  (is_unique=1)  on SubscriptionId, BucketDate
--   IX_JobAlertPendingSend_Status_NextAttempt   (is_unique=0)  on Status, NextAttemptAt


-- -----------------------------------------------------------------------------
-- 2. Latest run — did the most recent cycle succeed?
-- -----------------------------------------------------------------------------

SELECT TOP 5
    Id,
    StartDate,
    SendDate,
    FinishDate,
    DATEDIFF(SECOND, StartDate, COALESCE(FinishDate, GETUTCDATE())) AS DurationSeconds,
    EmailsSent,
    FailedCount,
    Deleted,
    Completed,
    Message
FROM JobAlertRun
ORDER BY Id DESC;

-- Expected for a healthy run: Completed=1, FinishDate populated, Message has
-- the per-run counters (Enqueued: N, Sent: N, Retried: N, Dead: N,
-- RecoveredInFlight: N, Purged: N, DeadPurged: N, InactiveDeleted: N,
-- ExpiredDeleted: N).


-- -----------------------------------------------------------------------------
-- 3. Queue state breakdown
-- -----------------------------------------------------------------------------

SELECT
    CASE Status
        WHEN 0 THEN '0 Pending'
        WHEN 1 THEN '1 InFlight'
        WHEN 2 THEN '2 Sent'
        WHEN 3 THEN '3 Failed'
        WHEN 4 THEN '4 Dead'
        ELSE CAST(Status AS varchar)
    END                       AS Status,
    COUNT(*)                  AS [Count],
    MIN(NextAttemptAt)        AS EarliestNextAttempt,
    MAX(UpdatedAt)            AS MostRecentUpdate
FROM JobAlertPendingSend
GROUP BY Status
ORDER BY Status;

-- Healthy steady state after a cycle finishes:
--   * Sent rows from this run (purged after SentRetentionDays, default 7)
--   * A handful of Dead rows (allowlist skips in staging, or genuine permanent
--     failures; purged after DeadRetentionDays, default 30)
--   * Zero InFlight (anything here is stuck — see section 5)
--   * Zero Pending unless retries are scheduled for the future


-- -----------------------------------------------------------------------------
-- 4. What happened in this run? (drill down on a specific correlation id)
-- -----------------------------------------------------------------------------

-- Replace with the CorrelationId from the JobAlertRun.Message log line, or use
-- the most recent run automatically:

DECLARE @runId UNIQUEIDENTIFIER = (
    SELECT TOP 1 CorrelationId
    FROM JobAlertPendingSend
    ORDER BY CreatedAt DESC
);

SELECT
    p.Id,
    p.SubscriptionId,
    s.Email,
    p.BucketDate,
    CASE p.Status
        WHEN 0 THEN 'Pending'
        WHEN 1 THEN 'InFlight'
        WHEN 2 THEN 'Sent'
        WHEN 3 THEN 'Failed'
        WHEN 4 THEN 'Dead'
    END                AS Status,
    p.AttemptCount,
    p.NextAttemptAt,
    p.LastError,
    p.UpdatedAt
FROM JobAlertPendingSend p
LEFT JOIN JobAlert s ON s.Id = p.SubscriptionId
WHERE p.CorrelationId = @runId
ORDER BY p.Status, p.SubscriptionId;


-- -----------------------------------------------------------------------------
-- 5. Stuck-row check — anything InFlight beyond the expected window?
-- -----------------------------------------------------------------------------

-- A row that's been InFlight longer than InFlightTimeout (default 30 minutes)
-- is going to be reclaimed by the next drain — but if you see persistent rows
-- here something is wrong (worker crashed mid-send, or the recurring scheduler
-- isn't running).

SELECT
    Id,
    SubscriptionId,
    AttemptCount,
    UpdatedAt,
    DATEDIFF(MINUTE, UpdatedAt, GETUTCDATE()) AS MinutesSinceUpdate
FROM JobAlertPendingSend
WHERE Status = 1  -- InFlight
ORDER BY UpdatedAt;


-- -----------------------------------------------------------------------------
-- 6. Subscriptions disabled by failure threshold
-- -----------------------------------------------------------------------------

-- After enough Dead rows pile up against a single subscription, FailedCount
-- crosses MaxFailuresBeforeDisabling (default 7) and the subscription is
-- deactivated. Use this to spot subscribers that have been disabled this way.

SELECT Email, Culture, CreateDate, LastSendDate, EmailsSent, FailedCount, Active
FROM JobAlert
WHERE FailedCount > 0
ORDER BY FailedCount DESC, LastSendDate DESC;


-- -----------------------------------------------------------------------------
-- 7. "What would have been emailed" (staging shadow-run accounting)
-- -----------------------------------------------------------------------------

-- When RecipientAllowlist is set, non-matching subscribers are marked Dead with
-- a specific LastError. This counts exactly how many emails would have gone out
-- in production, broken down by what happened to them.

SELECT
    CASE
        WHEN Status = 2                                                  THEN 'Sent (allowlisted)'
        WHEN Status = 4 AND LastError LIKE '%not on allowlist%'          THEN 'Skipped (allowlist)'
        WHEN Status = 4 AND LastError LIKE '%Subscription is inactive%'  THEN 'Skipped (inactive)'
        WHEN Status = 4 AND LastError LIKE '%no longer exists%'          THEN 'Skipped (deleted)'
        WHEN Status = 4                                                  THEN 'Dead (other — see LastError)'
        WHEN Status = 0                                                  THEN 'Pending (retry scheduled)'
        WHEN Status = 1                                                  THEN 'InFlight'
        WHEN Status = 3                                                  THEN 'Failed'
    END               AS Outcome,
    COUNT(*)          AS [Count]
FROM JobAlertPendingSend
WHERE BucketDate = CAST(GETUTCDATE() AS date)
GROUP BY
    CASE
        WHEN Status = 2                                                  THEN 'Sent (allowlisted)'
        WHEN Status = 4 AND LastError LIKE '%not on allowlist%'          THEN 'Skipped (allowlist)'
        WHEN Status = 4 AND LastError LIKE '%Subscription is inactive%'  THEN 'Skipped (inactive)'
        WHEN Status = 4 AND LastError LIKE '%no longer exists%'          THEN 'Skipped (deleted)'
        WHEN Status = 4                                                  THEN 'Dead (other — see LastError)'
        WHEN Status = 0                                                  THEN 'Pending (retry scheduled)'
        WHEN Status = 1                                                  THEN 'InFlight'
        WHEN Status = 3                                                  THEN 'Failed'
    END
ORDER BY [Count] DESC;


-- -----------------------------------------------------------------------------
-- 8. Reset between test runs (DEV ONLY — never in production)
-- -----------------------------------------------------------------------------

-- The cycle is idempotent on (SubscriptionId, BucketDate), so to test sending
-- again on the same UTC day you need to either bump the date or wipe the rows.
-- Two options, both DEV-ONLY:

-- (a) Nuke today's bucket entirely — next cycle re-enqueues everyone:
-- DELETE FROM JobAlertPendingSend WHERE BucketDate = CAST(GETUTCDATE() AS date);

-- (b) Reset failure counters and re-activate subscriptions that got disabled
--     by a deliberate SMTP-down test:
-- UPDATE JobAlert SET FailedCount = 0, Active = 1
-- WHERE FailedCount > 0;

-- (c) Force the runs table empty (purely cosmetic — affects dashboard only):
-- DELETE FROM JobAlertRun;
