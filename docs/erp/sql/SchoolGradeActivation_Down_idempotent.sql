BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    EXEC(N'IF EXISTS (SELECT 1 FROM [SchoolGrades] WHERE [ActivatedAt] IS NOT NULL)
        THROW 50008, N''SchoolGradeActivation cannot be rolled back: a grade has been activated. Nothing was changed.'', 1;');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    DROP TABLE [SchoolGrades];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217202211_SchoolGradeActivation';
END;

COMMIT;
GO

