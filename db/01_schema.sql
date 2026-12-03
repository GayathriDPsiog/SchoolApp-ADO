-- =============================================
-- SchoolApp (ADO.NET) - Database schema
-- Creates SchoolAppDb with Users and StudentRecords.
-- Safe to re-run: drops and recreates the tables (DELETES their data).
-- =============================================

IF DB_ID('SchoolAppDb') IS NULL
    CREATE DATABASE SchoolAppDb;
GO

USE SchoolAppDb;
GO

-- Drop child table first: StudentRecords depends on Users (foreign keys)
IF OBJECT_ID('dbo.StudentRecords', 'U') IS NOT NULL DROP TABLE dbo.StudentRecords;
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL DROP TABLE dbo.Users;
GO

CREATE TABLE dbo.Users (
    UserId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName      NVARCHAR(100)  NOT NULL,
    DateOfBirth   DATE           NOT NULL,
    Role          NVARCHAR(10)   NOT NULL
                  CONSTRAINT CK_Users_Role CHECK (Role IN ('Student', 'Teacher')),
    Email         NVARCHAR(256)  NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash  NVARCHAR(500)  NOT NULL,
    CreatedAt     DATETIME2      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.StudentRecords (
    RecordId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StudentRecords PRIMARY KEY,
    StudentId  INT            NOT NULL
               CONSTRAINT FK_Records_Student REFERENCES dbo.Users(UserId),
    Subject    NVARCHAR(100)  NOT NULL,
    Marks      DECIMAL(5,2)   NOT NULL
               CONSTRAINT CK_Records_Marks CHECK (Marks BETWEEN 0 AND 100),
    ExamDate   DATE           NOT NULL,
    CreatedBy  INT            NOT NULL
               CONSTRAINT FK_Records_Teacher REFERENCES dbo.Users(UserId)
);
GO