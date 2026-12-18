BEGIN TRANSACTION;
IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    EXEC(N'IF EXISTS (SELECT 1 FROM [SchoolPolicies]) OR EXISTS (SELECT 1 FROM [SchoolPolicyCategories]) OR EXISTS (SELECT 1 FROM [SchoolPolicyAttachments])
        THROW 50007, N''SchoolPoliciesModule cannot be rolled back: school policies or categories exist. Nothing was changed.'', 1;');
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    DROP TABLE [SchoolPolicyAttachments];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    DROP TABLE [SchoolPolicies];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    DROP TABLE [SchoolPolicyCategories];
END;

IF EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule'
)
BEGIN
    DELETE FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217045129_SchoolPoliciesModule';
END;

COMMIT;
GO

