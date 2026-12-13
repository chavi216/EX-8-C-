IF DB_ID(N'GemachDb') IS NOT NULL
BEGIN
    ALTER DATABASE GemachDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE GemachDb;
END
GO

CREATE DATABASE GemachDb;
GO

USE GemachDb;
GO

-- חברי הגמ"ח
CREATE TABLE Members (
    MemberId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Members PRIMARY KEY,
    FullName   NVARCHAR(100) NOT NULL,
    Phone      VARCHAR(20)   NOT NULL,
    City       NVARCHAR(50)  NOT NULL,
    IsBlocked  BIT           NOT NULL CONSTRAINT DF_Members_IsBlocked DEFAULT (0),
    JoinedAt   DATE          NOT NULL
);

-- פריטי ציוד
CREATE TABLE Items (
    ItemId            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Items PRIMARY KEY,
    Name              NVARCHAR(100) NOT NULL,
    Category          NVARCHAR(50)  NOT NULL,
    TotalQuantity     INT           NOT NULL,
    AvailableQuantity INT           NOT NULL,
    DepositPerUnit    DECIMAL(10,2) NOT NULL,
    RowVersion        ROWVERSION    NOT NULL,
    CONSTRAINT CK_Items_Quantities CHECK (AvailableQuantity >= 0 AND AvailableQuantity <= TotalQuantity),
    CONSTRAINT CK_Items_Deposit    CHECK (DepositPerUnit >= 0)
);

-- השאלות
CREATE TABLE Loans (
    LoanId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Loans PRIMARY KEY,
    MemberId    INT           NOT NULL CONSTRAINT FK_Loans_Members REFERENCES Members(MemberId),
    LoanDate    DATETIME2(0)  NOT NULL CONSTRAINT DF_Loans_LoanDate DEFAULT (SYSDATETIME()),
    DueDate     DATE          NOT NULL,
    ReturnedAt  DATETIME2(0)  NULL,
    DepositPaid DECIMAL(10,2) NOT NULL,
    Status      NVARCHAR(20)  NOT NULL CONSTRAINT DF_Loans_Status DEFAULT (N'Active'),
    RowVersion  ROWVERSION    NOT NULL,
    CONSTRAINT CK_Loans_Status CHECK (Status IN (N'Active', N'Returned'))
);

-- אילו פריטים וכמה יחידות בכל השאלה
CREATE TABLE LoanItems (
    LoanId   INT NOT NULL CONSTRAINT FK_LoanItems_Loans REFERENCES Loans(LoanId) ON DELETE CASCADE,
    ItemId   INT NOT NULL CONSTRAINT FK_LoanItems_Items REFERENCES Items(ItemId),
    Quantity INT NOT NULL CONSTRAINT CK_LoanItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT PK_LoanItems PRIMARY KEY (LoanId, ItemId)
);

-- יומן פעולות
CREATE TABLE ActivityLog (
    LogId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityLog PRIMARY KEY,
    LoanId    INT           NULL CONSTRAINT FK_ActivityLog_Loans REFERENCES Loans(LoanId),
    EventType NVARCHAR(50)  NOT NULL,
    Details   NVARCHAR(400) NULL,
    CreatedAt DATETIME2(0)  NOT NULL CONSTRAINT DF_ActivityLog_CreatedAt DEFAULT (SYSDATETIME())
);
GO

-- ===== נתוני דוגמה =====

INSERT INTO Members (FullName, Phone, City, IsBlocked, JoinedAt) VALUES
(N'משה כהן',      '050-0000001', N'ירושלים',        0, '2023-03-12'),
(N'רחל לוי',      '052-0000002', N'בני ברק',        0, '2026-06-01'),
(N'אברהם מזרחי',  '053-0000003', N'אלעד',           0, '2024-09-20'),
(N'לאה פרידמן',   '054-0000004', N'בית שמש',        0, '2026-10-15'),
(N'יוסף אזולאי',  '058-0000005', N'מודיעין עילית',  1, '2022-01-05');   -- חבר חסום

-- הכמות הזמינה = הכמות הכוללת פחות מה שמושאל כרגע בהשאלות פעילות
INSERT INTO Items (Name, Category, TotalQuantity, AvailableQuantity, DepositPerUnit) VALUES
(N'כיסא מתקפל',            N'ריהוט',  120, 80,   5.00),
(N'שולחן מתקפל 180 ס"מ',   N'ריהוט',   20, 12,  40.00),
(N'מיחם 40 ליטר',          N'מטבח',     2,  1, 150.00),   -- נשאר מיחם אחד בלבד
(N'פלטה גדולה',            N'מטבח',     6,  4,  80.00),
(N'מפת שולחן לבנה',        N'טקסטיל',  50, 30,  10.00),
(N'עגלת הגשה',             N'מטבח',     2,  2, 200.00);

-- השאלה 1: הוחזרה. השאלה 2: פעילה. השאלה 3: פעילה ובאיחור.
-- חברים ותיקים (משה, אברהם) קיבלו 10% הנחה על הפיקדון.
INSERT INTO Loans (MemberId, LoanDate, DueDate, ReturnedAt, DepositPaid, Status) VALUES
(1, '2026-11-20T10:00:00', '2026-11-24', '2026-11-24T18:30:00', 315.00, N'Returned'),
(2, '2026-11-25T09:15:00', '2026-12-01', NULL,                  670.00, N'Active'),
(3, '2026-11-15T16:00:00', '2026-11-18', NULL,                  324.00, N'Active');

INSERT INTO LoanItems (LoanId, ItemId, Quantity) VALUES
(1, 1, 30), (1, 2, 5),
(2, 1, 40), (2, 2, 8), (2, 3, 1),
(3, 4, 2),  (3, 5, 20);

INSERT INTO ActivityLog (LoanId, EventType, Details, CreatedAt) VALUES
(1, N'LoanCreated',  N'30 כיסאות, 5 שולחנות',         '2026-11-20T10:00:00'),
(1, N'LoanReturned', NULL,                            '2026-11-24T18:30:00'),
(2, N'LoanCreated',  N'40 כיסאות, 8 שולחנות, מיחם',  '2026-11-25T09:15:00'),
(3, N'LoanCreated',  N'2 פלטות, 20 מפות',             '2026-11-15T16:00:00');
GO
