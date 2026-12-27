-- =====================================================================
-- CƠ SỞ DỮ LIỆU: WEBSITE CHIA SẺ TÀI LIỆU HỌC TẬP CHO SINH VIÊN (EduShare)
-- Mã đề: 8141553 | GVHD: Ngô Thị Lan
-- Hệ quản trị CSDL: Microsoft SQL Server (SSMS 2019 / 2022 / LocalDB)
-- =====================================================================

IF DB_ID(N'TailieuSinhVienDb') IS NULL
BEGIN
    CREATE DATABASE [TailieuSinhVienDb];
END
GO

USE [TailieuSinhVienDb];
GO

-- Xóa bảng cũ theo thứ tự phụ thuộc khóa ngoại (nếu chạy lại script)
IF OBJECT_ID(N'dbo.Ratings', N'U') IS NOT NULL DROP TABLE dbo.Ratings;
IF OBJECT_ID(N'dbo.Comments', N'U') IS NOT NULL DROP TABLE dbo.Comments;
IF OBJECT_ID(N'dbo.DownloadLogs', N'U') IS NOT NULL DROP TABLE dbo.DownloadLogs;
IF OBJECT_ID(N'dbo.Documents', N'U') IS NOT NULL DROP TABLE dbo.Documents;
IF OBJECT_ID(N'dbo.Subjects', N'U') IS NOT NULL DROP TABLE dbo.Subjects;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Faculties', N'U') IS NOT NULL DROP TABLE dbo.Faculties;
GO

-- 1. Bảng Faculties: Danh mục Khoa
CREATE TABLE dbo.Faculties (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Code NVARCHAR(20) NOT NULL UNIQUE,
    Name NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO

-- 2. Bảng Users: Người dùng (Sinh viên & Quản trị viên)
CREATE TABLE dbo.Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    StudentCode NVARCHAR(30) NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(20) NOT NULL DEFAULT N'student' CHECK (Role IN (N'student', N'admin')),
    FacultyId INT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT N'active' CHECK (Status IN (N'active', N'locked')),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Users_Faculties FOREIGN KEY (FacultyId)
        REFERENCES dbo.Faculties(Id) ON DELETE SET NULL
);
GO

-- 3. Bảng Subjects: Danh mục Môn học (thuộc Khoa)
CREATE TABLE dbo.Subjects (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    FacultyId INT NOT NULL,
    Code NVARCHAR(20) NOT NULL UNIQUE,
    Name NVARCHAR(150) NOT NULL,
    Credits TINYINT NOT NULL DEFAULT 3 CHECK (Credits BETWEEN 1 AND 10),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Subjects_Faculties FOREIGN KEY (FacultyId)
        REFERENCES dbo.Faculties(Id) ON DELETE CASCADE
);
GO

-- 4. Bảng Documents: Tài liệu học tập (PDF, DOCX, PPTX)
CREATE TABLE dbo.Documents (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    SubjectId INT NOT NULL,
    Title NVARCHAR(255) NOT NULL,
    Description NVARCHAR(2000) NULL,
    OriginalName NVARCHAR(255) NOT NULL,
    StoredPath NVARCHAR(255) NOT NULL,
    FileExt NVARCHAR(10) NOT NULL CHECK (FileExt IN (N'pdf', N'docx', N'pptx')),
    MimeType NVARCHAR(150) NOT NULL,
    FileSize BIGINT NOT NULL,
    Downloads INT NOT NULL DEFAULT 0,
    Status NVARCHAR(20) NOT NULL DEFAULT N'pending' CHECK (Status IN (N'pending', N'approved', N'hidden')),
    RejectReason NVARCHAR(255) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Documents_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Documents_Subjects FOREIGN KEY (SubjectId)
        REFERENCES dbo.Subjects(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_Documents_Subject_Status ON dbo.Documents(SubjectId, Status);
CREATE INDEX IX_Documents_Downloads ON dbo.Documents(Downloads DESC);
GO

-- 5. Bảng DownloadLogs: Nhật ký tải xuống (phục vụ thống kê theo tháng)
CREATE TABLE dbo.DownloadLogs (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocumentId INT NOT NULL,
    UserId INT NULL,
    DownloadedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_DownloadLogs_Documents FOREIGN KEY (DocumentId)
        REFERENCES dbo.Documents(Id) ON DELETE CASCADE,
    CONSTRAINT FK_DownloadLogs_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE SET NULL
);
GO

CREATE INDEX IX_DownloadLogs_Doc_Time ON dbo.DownloadLogs(DocumentId, DownloadedAt);
GO

-- 6. Bảng Comments: Bình luận tài liệu
CREATE TABLE dbo.Comments (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocumentId INT NOT NULL,
    UserId INT NOT NULL,
    Content NVARCHAR(1000) NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT N'visible' CHECK (Status IN (N'visible', N'hidden')),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Comments_Documents FOREIGN KEY (DocumentId)
        REFERENCES dbo.Documents(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Comments_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE NO ACTION
);
GO

-- 7. Bảng Ratings: Đánh giá 1 - 5 sao (mỗi user 1 lần / 1 tài liệu)
CREATE TABLE dbo.Ratings (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    DocumentId INT NOT NULL,
    UserId INT NOT NULL,
    Stars TINYINT NOT NULL CHECK (Stars BETWEEN 1 AND 5),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Ratings_Doc_User UNIQUE (DocumentId, UserId),
    CONSTRAINT FK_Ratings_Documents FOREIGN KEY (DocumentId)
        REFERENCES dbo.Documents(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Ratings_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE NO ACTION
);
GO

-- =====================================================================
-- DỮ LIỆU MẪU (Khi chạy ứng dụng ASP.NET Core MVC lần đầu, DbInitializer
-- sẽ tự tạo mật khẩu chuẩn PBKDF2/PasswordHasher cho Admin và Sinh viên!)
-- =====================================================================

INSERT INTO dbo.Faculties (Code, Name, Description) VALUES
(N'CNTT', N'Công nghệ Thông tin', N'Đào tạo kỹ thuật phần mềm, mạng máy tính và hệ thống thông tin.'),
(N'KT', N'Kinh tế & Quản trị', N'Đào tạo tài chính, kế toán, marketing và quản trị kinh doanh.'),
(N'NN', N'Ngoại ngữ', N'Đào tạo tiếng Anh, tiếng Trung và biên phiên dịch.'),
(N'CK', N'Cơ khí & Tự động hóa', N'Đào tạo kỹ thuật cơ khí, điện tử và điều khiển tự động.');
GO

INSERT INTO dbo.Subjects (FacultyId, Code, Name, Credits) VALUES
(1, N'IT201', N'Cấu trúc dữ liệu & Giải thuật', 3),
(1, N'IT202', N'Cơ sở dữ liệu & SQL Server', 3),
(1, N'IT301', N'Lập trình Web (ASP.NET Core MVC)', 3),
(1, N'IT305', N'An toàn thông tin', 2),
(2, N'EC101', N'Kinh tế vi mô', 3),
(2, N'EC204', N'Nguyên lý kế toán', 3),
(3, N'EN102', N'Tiếng Anh học thuật 2', 3),
(4, N'ME201', N'Kỹ thuật điều khiển tự động', 3);
GO

-- Tài khoản mẫu (PasswordHash sẽ được ứng dụng ASP.NET tự cập nhật nếu để rỗng hoặc placeholder)
INSERT INTO dbo.Users (FullName, Email, StudentCode, PasswordHash, Role, FacultyId, Status) VALUES
(N'Quản trị viên Hệ thống', N'admin@viu.edu.vn', N'ADMIN001', N'SEED_ADMIN', N'admin', 1, N'active'),
(N'Nguyễn Văn An', N'an.nguyen@sv.viu.edu.vn', N'22110001', N'SEED_STUDENT', N'student', 1, N'active'),
(N'Trần Thị Bình', N'binh.tran@sv.viu.edu.vn', N'22110002', N'SEED_STUDENT', N'student', 1, N'active'),
(N'Lê Minh Châu', N'chau.le@sv.viu.edu.vn', N'22120015', N'SEED_STUDENT', N'student', 2, N'active');
GO

INSERT INTO dbo.Documents (UserId, SubjectId, Title, Description, OriginalName, StoredPath, FileExt, MimeType, FileSize, Downloads, Status) VALUES
(2, 3, N'Giáo trình ASP.NET Core MVC căn bản đến nâng cao', N'Tổng hợp Routing, Controller, Entity Framework Core, Razor View và Cookie Authentication.', N'GiaoTrinh_ASPNET_MVC.pdf', N'sample_aspnet.pdf', N'pdf', N'application/pdf', 2457600, 148, N'approved'),
(3, 2, N'Đề cương ôn tập SQL Server & Chuẩn hóa 3NF', N'Bài tập thiết kế ERD, chuẩn hóa dữ liệu và truy vấn T-SQL nâng cao.', N'DeCuong_SQLServer.pdf', N'sample_sqlserver.pdf', N'pdf', N'application/pdf', 1536000, 112, N'approved'),
(2, 1, N'Slide bài giảng Cấu trúc dữ liệu & Giải thuật', N'Cây nhị phân, đồ thị, quy hoạch động và đánh giá độ phức tạp.', N'Slide_CTDL_GT.pptx', N'sample_ctdl.pptx', N'pptx', N'application/vnd.openxmlformats-officedocument.presentationml.presentation', 3145728, 95, N'approved'),
(3, 4, N'Phòng chống SQL Injection, XSS và Upload độc hại', N'Tài liệu thực hành kiểm thử bảo mật OWASP cho ứng dụng ASP.NET Core.', N'BaoMat_OWASP.pdf', N'sample_security.pdf', N'pdf', N'application/pdf', 1843200, 134, N'approved'),
(4, 5, N'Bài tập có lời giải Kinh tế vi mô', N'50 câu hỏi trắc nghiệm và tự luận cung cầu có đáp án chi tiết.', N'BaiTap_KinhTeViMo.docx', N'sample_ktvm.docx', N'docx', N'application/vnd.openxmlformats-officedocument.wordprocessingml.document', 819200, 76, N'approved');
GO

INSERT INTO dbo.DownloadLogs (DocumentId, UserId, DownloadedAt) VALUES
(1, 3, SYSDATETIME()), (1, 4, SYSDATETIME()), (1, 2, SYSDATETIME()),
(2, 2, SYSDATETIME()), (4, 3, SYSDATETIME()), (4, 4, SYSDATETIME());
GO

INSERT INTO dbo.Comments (DocumentId, UserId, Content) VALUES
(1, 3, N'Tài liệu rất rõ ràng, phần EF Core và Authorize dễ áp dụng cho đồ án.'),
(2, 2, N'Phần bài tập chuẩn hóa 3NF sát đề thi cuối kỳ.'),
(4, 2, N'Giúp hiểu rõ cách chống SQL Injection bằng Parameterized Query.');
GO

INSERT INTO dbo.Ratings (DocumentId, UserId, Stars) VALUES
(1, 3, 5), (1, 4, 5), (2, 2, 5), (3, 3, 4), (4, 2, 5);
GO
