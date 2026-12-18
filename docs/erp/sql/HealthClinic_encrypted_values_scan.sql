-- READ-ONLY. Counts Health & Clinic values written by the former field cipher (v{keyVersion}:base64, removed 18 Dec 2026, record
-- docs/erp/HEALTH_CLINIC_NO_ENCRYPTION_2026-12-18.md) per table, column and key version. Run it once on a database before the
-- current build runs on it: EncryptedValues > 0 means values this build cannot read (live: 0 on 18 Dec 2026). Changes nothing.
-- Clinic FILES written before that date were encrypted on disk (Storage:ClinicFiles): they no longer match their recorded hash.
SET NOCOUNT ON;
CREATE TABLE #r (tbl nvarchar(300) COLLATE Latin1_General_BIN2, col nvarchar(300) COLLATE Latin1_General_BIN2, ver nvarchar(12) COLLATE Latin1_General_BIN2, n int);
DECLARE @sql nvarchar(max) = N'';
SELECT @sql = @sql + N'INSERT #r SELECT N''' + s.name + N'.' + t.name + N''', N''' + c.name + N''', LEFT(' + QUOTENAME(c.name) + N', CHARINDEX('':'', ' + QUOTENAME(c.name) + N')), COUNT(*) FROM ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name)
  + N' WHERE ' + QUOTENAME(c.name) + N' LIKE N''v[0-9]%:%'' AND LEN(' + QUOTENAME(c.name) + N') > 30 GROUP BY LEFT(' + QUOTENAME(c.name) + N', CHARINDEX('':'', ' + QUOTENAME(c.name) + N'));' + CHAR(10)
FROM sys.columns c JOIN sys.tables t ON t.object_id = c.object_id JOIN sys.schemas s ON s.schema_id = t.schema_id JOIN sys.types ty ON ty.user_type_id = c.user_type_id
WHERE ty.name IN (N'nvarchar', N'varchar') AND (c.max_length = -1 OR c.max_length >= 60) AND t.is_ms_shipped = 0 AND t.name NOT LIKE N'Backup[_]%';
EXEC (@sql);
SELECT ISNULL((SELECT SUM(n) FROM #r), 0) AS EncryptedValues, (SELECT COUNT(DISTINCT tbl + col) FROM #r) AS Columns, ISNULL((SELECT STRING_AGG(ver, N',') FROM (SELECT DISTINCT ver FROM #r) v), N'-') AS KeyVersions;
SELECT tbl, col, ver, n FROM #r ORDER BY tbl, col;
