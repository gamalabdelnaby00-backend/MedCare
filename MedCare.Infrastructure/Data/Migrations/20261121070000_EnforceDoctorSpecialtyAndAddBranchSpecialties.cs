
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MedCare.Infrastructure.Data.Migrations;

public partial class EnforceDoctorSpecialtyAndAddBranchSpecialties : Migration
{

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Ensure each doctor has only one specialty.
        migrationBuilder.Sql(@"
IF EXISTS
(
    SELECT DoctorId
    FROM dbo.DoctorSpecialties
    GROUP BY DoctorId
    HAVING COUNT(*) > 1
)
    THROW 51000,
    'A doctor has more than one specialty. Resolve duplicates first.',
    1;
");

        // Change DoctorSpecialties primary key to DoctorId.
        migrationBuilder.DropPrimaryKey(
            name: "PK_DoctorSpecialties",
            table: "DoctorSpecialties");

        migrationBuilder.AddPrimaryKey(
            name: "PK_DoctorSpecialties",
            table: "DoctorSpecialties",
            column: "DoctorId");

        // Normalize BranchSpecialties to the current composite-key model.
        // Migration 20261121040000 may already have created the legacy Id-based table,
        // so this migration upgrades it in-place instead of attempting a second CREATE TABLE.
        migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.BranchSpecialties', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BranchSpecialties
    (
        BranchId uniqueidentifier NOT NULL,
        SpecialtyId uniqueidentifier NOT NULL,
        IsActive bit NOT NULL CONSTRAINT DF_BranchSpecialties_IsActive DEFAULT (1),
        CONSTRAINT PK_BranchSpecialties PRIMARY KEY (BranchId, SpecialtyId),
        CONSTRAINT FK_BranchSpecialties_Branches_BranchId
            FOREIGN KEY (BranchId) REFERENCES dbo.Branches(Id),
        CONSTRAINT FK_BranchSpecialties_Specialties_SpecialtyId
            FOREIGN KEY (SpecialtyId) REFERENCES dbo.Specialties(Id)
    );
END
ELSE
BEGIN
    DECLARE @branchSpecialtyPk sysname;
    SELECT @branchSpecialtyPk = kc.name
    FROM sys.key_constraints kc
    WHERE kc.parent_object_id = OBJECT_ID(N'dbo.BranchSpecialties')
      AND kc.type = 'PK';

    IF @branchSpecialtyPk IS NOT NULL
        EXEC(N'ALTER TABLE dbo.BranchSpecialties DROP CONSTRAINT ' + QUOTENAME(@branchSpecialtyPk));

    IF EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.BranchSpecialties')
          AND name = N'IX_BranchSpecialties_BranchId_SpecialtyId'
    )
        DROP INDEX IX_BranchSpecialties_BranchId_SpecialtyId ON dbo.BranchSpecialties;

    -- Keep legacy columns and their values for data preservation. They are no longer
    -- mapped by EF, so defaults allow new inserts to omit them safely.
    IF COL_LENGTH(N'dbo.BranchSpecialties', N'Id') IS NOT NULL
       AND NOT EXISTS
       (
           SELECT 1 FROM sys.default_constraints dc
           INNER JOIN sys.columns c
               ON c.object_id = dc.parent_object_id
              AND c.column_id = dc.parent_column_id
           WHERE dc.parent_object_id = OBJECT_ID(N'dbo.BranchSpecialties')
             AND c.name = N'Id'
       )
        ALTER TABLE dbo.BranchSpecialties
            ADD CONSTRAINT DF_BranchSpecialties_LegacyId DEFAULT (NEWID()) FOR Id;

    IF COL_LENGTH(N'dbo.BranchSpecialties', N'CreatedAt') IS NOT NULL
       AND NOT EXISTS
       (
           SELECT 1 FROM sys.default_constraints dc
           INNER JOIN sys.columns c
               ON c.object_id = dc.parent_object_id
              AND c.column_id = dc.parent_column_id
           WHERE dc.parent_object_id = OBJECT_ID(N'dbo.BranchSpecialties')
             AND c.name = N'CreatedAt'
       )
        ALTER TABLE dbo.BranchSpecialties
            ADD CONSTRAINT DF_BranchSpecialties_LegacyCreatedAt DEFAULT (SYSUTCDATETIME()) FOR CreatedAt;

    ALTER TABLE dbo.BranchSpecialties
        ADD CONSTRAINT PK_BranchSpecialties PRIMARY KEY (BranchId, SpecialtyId);

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.default_constraints dc
        INNER JOIN sys.columns c
            ON c.object_id = dc.parent_object_id
           AND c.column_id = dc.parent_column_id
        WHERE dc.parent_object_id = OBJECT_ID(N'dbo.BranchSpecialties')
          AND c.name = N'IsActive'
    )
        ALTER TABLE dbo.BranchSpecialties
            ADD CONSTRAINT DF_BranchSpecialties_IsActive DEFAULT (1) FOR IsActive;
END;

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.BranchSpecialties')
      AND name = N'IX_BranchSpecialties_SpecialtyId'
)
    CREATE INDEX IX_BranchSpecialties_SpecialtyId
        ON dbo.BranchSpecialties(SpecialtyId);
");

        // Populate branch specialties from existing doctor assignments.
        migrationBuilder.Sql(@"
INSERT INTO dbo.BranchSpecialties
    (BranchId, SpecialtyId, IsActive)
SELECT DISTINCT
    db.BranchId,
    ds.SpecialtyId,
    1
FROM dbo.DoctorBranches db
INNER JOIN dbo.DoctorSpecialties ds
    ON ds.DoctorId = db.DoctorId
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.BranchSpecialties bs
    WHERE bs.BranchId = db.BranchId
      AND bs.SpecialtyId = ds.SpecialtyId
);
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DECLARE @branchSpecialtyPk sysname;
SELECT @branchSpecialtyPk = kc.name
FROM sys.key_constraints kc
WHERE kc.parent_object_id = OBJECT_ID(N'dbo.BranchSpecialties')
  AND kc.type = 'PK';

IF @branchSpecialtyPk IS NOT NULL
    EXEC(N'ALTER TABLE dbo.BranchSpecialties DROP CONSTRAINT ' + QUOTENAME(@branchSpecialtyPk));

IF COL_LENGTH(N'dbo.BranchSpecialties', N'Id') IS NULL
    ALTER TABLE dbo.BranchSpecialties ADD Id uniqueidentifier NOT NULL
        CONSTRAINT DF_BranchSpecialties_LegacyIdRollback DEFAULT (NEWID());

IF COL_LENGTH(N'dbo.BranchSpecialties', N'CreatedAt') IS NULL
    ALTER TABLE dbo.BranchSpecialties ADD CreatedAt datetime2 NOT NULL
        CONSTRAINT DF_BranchSpecialties_LegacyCreatedAtRollback DEFAULT (SYSUTCDATETIME());

IF COL_LENGTH(N'dbo.BranchSpecialties', N'UpdatedAt') IS NULL
    ALTER TABLE dbo.BranchSpecialties ADD UpdatedAt datetime2 NULL;

ALTER TABLE dbo.BranchSpecialties
    ADD CONSTRAINT PK_BranchSpecialties PRIMARY KEY (Id);

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.BranchSpecialties')
      AND name = N'IX_BranchSpecialties_BranchId_SpecialtyId'
)
    CREATE UNIQUE INDEX IX_BranchSpecialties_BranchId_SpecialtyId
        ON dbo.BranchSpecialties(BranchId, SpecialtyId);

IF EXISTS
(
    SELECT 1 FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON c.object_id = dc.parent_object_id
       AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.BranchSpecialties')
      AND c.name = N'IsActive'
      AND dc.name = N'DF_BranchSpecialties_IsActive'
)
    ALTER TABLE dbo.BranchSpecialties DROP CONSTRAINT DF_BranchSpecialties_IsActive;
");

        migrationBuilder.DropPrimaryKey(
            name: "PK_DoctorSpecialties",
            table: "DoctorSpecialties");

        migrationBuilder.AddPrimaryKey(
            name: "PK_DoctorSpecialties",
            table: "DoctorSpecialties",
            columns: new[] { "DoctorId", "SpecialtyId" });
    }
}
