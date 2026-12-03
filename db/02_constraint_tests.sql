-- =============================================
-- Constraint tests. Everything runs inside a transaction and is
-- ROLLED BACK at the end, so no test data is left in the database.
-- =============================================
USE SchoolAppDb;
GO

BEGIN TRANSACTION;

-- 1) Valid data: should succeed
INSERT INTO dbo.Users (FullName, DateOfBirth, Role, Email, PasswordHash)
VALUES ('Test Student', '2004-05-10', 'Student', 'student@test.com', 'not-a-real-hash');

INSERT INTO dbo.Users (FullName, DateOfBirth, Role, Email, PasswordHash)
VALUES ('Test Teacher', '1985-01-20', 'Teacher', 'teacher@test.com', 'not-a-real-hash');

DECLARE @studentId INT = (SELECT UserId FROM dbo.Users WHERE Email = 'student@test.com');
DECLARE @teacherId INT = (SELECT UserId FROM dbo.Users WHERE Email = 'teacher@test.com');

INSERT INTO dbo.StudentRecords (StudentId, Subject, Marks, ExamDate, CreatedBy)
VALUES (@studentId, 'Mathematics', 87.5, '2026-11-15', @teacherId);

-- 2) JOIN: Users joined TWICE (s = student, t = teacher)
SELECT r.RecordId, s.FullName AS Student, r.Subject, r.Marks, t.FullName AS EnteredBy
FROM dbo.StudentRecords r
INNER JOIN dbo.Users s ON s.UserId = r.StudentId
INNER JOIN dbo.Users t ON t.UserId = r.CreatedBy;

-- 3) Each of these MUST FAIL (red errors in Messages are expected)
INSERT INTO dbo.Users (FullName, DateOfBirth, Role, Email, PasswordHash)          -- Error 2627: duplicate email
VALUES ('Copy', '2000-01-01', 'Student', 'student@test.com', 'x');

INSERT INTO dbo.Users (FullName, DateOfBirth, Role, Email, PasswordHash)          -- Error 547: invalid role
VALUES ('Admin', '2000-01-01', 'Admin', 'admin@test.com', 'x');

INSERT INTO dbo.StudentRecords (StudentId, Subject, Marks, ExamDate, CreatedBy)   -- Error 547: marks > 100
VALUES (@studentId, 'Physics', 150, '2026-11-15', @teacherId);

INSERT INTO dbo.StudentRecords (StudentId, Subject, Marks, ExamDate, CreatedBy)   -- Error 547: student 999 doesn't exist
VALUES (999, 'Physics', 50, '2026-11-15', @teacherId);

ROLLBACK TRANSACTION;

-- 4) Proof that the rollback removed everything: should be 0 and 0
SELECT (SELECT COUNT(*) FROM dbo.Users) AS UsersLeft,
       (SELECT COUNT(*) FROM dbo.StudentRecords) AS RecordsLeft;