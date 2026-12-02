-- ============================================================
-- AAU Lost & Found System
-- Full Database Creation + Seed Script  (v5 – exact spec schema)
-- Run against: (LocalDB)\MSSQLLocalDB  or any SQL Server instance
-- Database name: LostAndFound
-- ============================================================

-- 1. Create the database if it does not exist
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'LostAndFound')
BEGIN
    CREATE DATABASE [LostAndFound];
END
GO

USE [LostAndFound];
GO

-- ============================================================
-- 2. USERS TABLE
--    Columns: UserId, StudentId, FullName, PasswordHash, Role
--    + Email (required by model) + UserName (set from StudentId)
-- ============================================================
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'Users' AND TABLE_SCHEMA = 'dbo'
)
BEGIN
    CREATE TABLE [dbo].[Users] (
        [UserId]    INT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        [StudentId] NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_StudentId UNIQUE,
        [FullName]  NVARCHAR(100) NOT NULL,
        [Email]     NVARCHAR(150) NOT NULL,
        [UserName]  NVARCHAR(100) NULL,
        [PasswordHash] NVARCHAR(256) NULL,
        [Role]      NVARCHAR(20)  NOT NULL CONSTRAINT DF_Users_Role DEFAULT 'User'
    );
    PRINT 'Created table: Users';
END
ELSE
BEGIN
    -- Migration: fix Email column if previously nullable
    IF EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'Email' AND IS_NULLABLE = 'YES'
    )
    BEGIN
        UPDATE [dbo].[Users] SET [Email] = 'unknown@aau.edu.jo' WHERE [Email] IS NULL;
        ALTER TABLE [dbo].[Users] ALTER COLUMN [Email] NVARCHAR(150) NOT NULL;
        PRINT 'Migration: Users.Email changed to NOT NULL';
    END
END
GO

-- Add UNIQUE on Email if missing (idempotent)
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'UQ_Users_Email' AND object_id = OBJECT_ID('dbo.Users')
)
BEGIN
    ALTER TABLE [dbo].[Users]
        ADD CONSTRAINT UQ_Users_Email UNIQUE ([Email]);
    PRINT 'Added constraint: UQ_Users_Email';
END
GO

-- ============================================================
-- 3. CATEGORIES TABLE
-- ============================================================
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'Categories' AND TABLE_SCHEMA = 'dbo'
)
BEGIN
    CREATE TABLE [dbo].[Categories] (
        [CategoryId]   INT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        [CategoryName] NVARCHAR(100) NOT NULL
    );
    PRINT 'Created table: Categories';
END
GO

-- ============================================================
-- 4. LOCATIONS TABLE
-- ============================================================
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'Locations' AND TABLE_SCHEMA = 'dbo'
)
BEGIN
    CREATE TABLE [dbo].[Locations] (
        [LocationId]   INT           IDENTITY(1,1) NOT NULL CONSTRAINT PK_Locations PRIMARY KEY,
        [LocationName] NVARCHAR(100) NOT NULL
    );
    PRINT 'Created table: Locations';
END
GO

-- ============================================================
-- 5. ITEMS TABLE
--    ItemType : 'Lost' or 'Found'
--    Status   : 'Pending', 'Claimed', 'Resolved'
-- ============================================================
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'Items' AND TABLE_SCHEMA = 'dbo'
)
BEGIN
    CREATE TABLE [dbo].[Items] (
        [ItemId]        INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Items PRIMARY KEY,
        [Title]         NVARCHAR(100)  NOT NULL,
        [Description]   NVARCHAR(500)  NOT NULL,
        [ItemType]      NVARCHAR(10)   NOT NULL
            CONSTRAINT CK_Items_ItemType CHECK ([ItemType] IN ('Lost', 'Found')),
        [Date]          NVARCHAR(20)   NOT NULL,
        [Status]        NVARCHAR(20)   NOT NULL
            CONSTRAINT DF_Items_Status DEFAULT 'Pending'
            CONSTRAINT CK_Items_Status CHECK ([Status] IN ('Pending', 'Claimed', 'Resolved')),
        [ImagePath]     NVARCHAR(260)  NULL,
        [ReporterName]  NVARCHAR(100)  NOT NULL,
        [ReporterEmail] NVARCHAR(150)  NOT NULL,
        [UserId]        INT            NOT NULL,
        [CategoryId]    INT            NULL,
        [LocationId]    INT            NULL
    );
    PRINT 'Created table: Items';
END
ELSE
BEGIN
    -- Migration: add LocationId if missing
    IF NOT EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME = 'Items' AND COLUMN_NAME = 'LocationId'
    )
    BEGIN
        ALTER TABLE [dbo].[Items] ADD [LocationId] INT NULL;
        PRINT 'Migration: Added column Items.LocationId';
    END
END
GO

-- ============================================================
-- 6. MESSAGES TABLE  (exact spec schema)
--    Messages(MessageId, SenderId, ReceiverId, ItemId,
--             MessageText, Date)
-- ============================================================
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'Messages' AND TABLE_SCHEMA = 'dbo'
)
BEGIN
    CREATE TABLE [dbo].[Messages] (
        [MessageId]   INT            IDENTITY(1,1) NOT NULL CONSTRAINT PK_Messages PRIMARY KEY,
        [SenderId]    INT            NOT NULL,
        [ReceiverId]  INT            NOT NULL,
        [ItemId]      INT            NOT NULL,
        [MessageText] NVARCHAR(2000) NOT NULL,
        [Date]        DATETIME       NOT NULL CONSTRAINT DF_Messages_Date DEFAULT GETDATE()
    );
    PRINT 'Created table: Messages';
END
GO

-- ============================================================
-- 7. FOREIGN KEY CONSTRAINTS  (all idempotent)
-- ============================================================

-- 7a. Items.UserId → Users.UserId
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Items_Users' AND parent_object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    ALTER TABLE [dbo].[Items]
        ADD CONSTRAINT FK_Items_Users
        FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([UserId]);
    PRINT 'Added FK: FK_Items_Users';
END
GO

-- 7b. Items.CategoryId → Categories.CategoryId
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Items_Categories' AND parent_object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    ALTER TABLE [dbo].[Items]
        ADD CONSTRAINT FK_Items_Categories
        FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories]([CategoryId]);
    PRINT 'Added FK: FK_Items_Categories';
END
GO

-- 7c. Items.LocationId → Locations.LocationId
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Items_Locations' AND parent_object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    ALTER TABLE [dbo].[Items]
        ADD CONSTRAINT FK_Items_Locations
        FOREIGN KEY ([LocationId]) REFERENCES [dbo].[Locations]([LocationId]);
    PRINT 'Added FK: FK_Items_Locations';
END
GO

-- 7d. Messages.SenderId → Users.UserId
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Messages_Sender' AND parent_object_id = OBJECT_ID('dbo.Messages')
)
BEGIN
    ALTER TABLE [dbo].[Messages]
        ADD CONSTRAINT FK_Messages_Sender
        FOREIGN KEY ([SenderId]) REFERENCES [dbo].[Users]([UserId]);
    PRINT 'Added FK: FK_Messages_Sender';
END
GO

-- 7e. Messages.ReceiverId → Users.UserId
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Messages_Receiver' AND parent_object_id = OBJECT_ID('dbo.Messages')
)
BEGIN
    ALTER TABLE [dbo].[Messages]
        ADD CONSTRAINT FK_Messages_Receiver
        FOREIGN KEY ([ReceiverId]) REFERENCES [dbo].[Users]([UserId]);
    PRINT 'Added FK: FK_Messages_Receiver';
END
GO

-- 7f. Messages.ItemId → Items.ItemId  (CASCADE: deleting item removes its messages)
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_Messages_Item' AND parent_object_id = OBJECT_ID('dbo.Messages')
)
BEGIN
    ALTER TABLE [dbo].[Messages]
        ADD CONSTRAINT FK_Messages_Item
        FOREIGN KEY ([ItemId]) REFERENCES [dbo].[Items]([ItemId])
        ON DELETE CASCADE;
    PRINT 'Added FK: FK_Messages_Item (CASCADE)';
END
GO

-- ============================================================
-- 8. CHECK CONSTRAINTS  (idempotent)
-- ============================================================

-- 8a. Items.ItemType must be 'Lost' or 'Found'
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = 'CK_Items_ItemType' AND parent_object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    ALTER TABLE [dbo].[Items]
        ADD CONSTRAINT CK_Items_ItemType CHECK ([ItemType] IN ('Lost', 'Found'));
    PRINT 'Added CHECK: CK_Items_ItemType';
END
GO

-- 8b. Items.Status must be one of the three allowed values
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = 'CK_Items_Status' AND parent_object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    ALTER TABLE [dbo].[Items]
        ADD CONSTRAINT CK_Items_Status
        CHECK ([Status] IN ('Pending', 'Claimed', 'Resolved'));
    PRINT 'Added CHECK: CK_Items_Status';
END
GO

-- ============================================================
-- 9. PERFORMANCE INDEXES  (idempotent)
-- ============================================================

-- 9a. Messages by ReceiverId  — used by Inbox query
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Messages_ReceiverId' AND object_id = OBJECT_ID('dbo.Messages')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Messages_ReceiverId
        ON [dbo].[Messages] ([ReceiverId] ASC)
        INCLUDE ([SenderId], [ItemId], [MessageText], [Date]);
    PRINT 'Added index: IX_Messages_ReceiverId';
END
GO

-- 9b. Messages by SenderId  — used by Sent query
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Messages_SenderId' AND object_id = OBJECT_ID('dbo.Messages')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Messages_SenderId
        ON [dbo].[Messages] ([SenderId] ASC)
        INCLUDE ([ReceiverId], [ItemId], [MessageText], [Date]);
    PRINT 'Added index: IX_Messages_SenderId';
END
GO

-- 9c. Items by UserId  — used by MyItems
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Items_UserId' AND object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Items_UserId ON [dbo].[Items] ([UserId]);
    PRINT 'Added index: IX_Items_UserId';
END
GO

-- 9d. Items by Status  — used by filter on Index page
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_Items_Status' AND object_id = OBJECT_ID('dbo.Items')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Items_Status ON [dbo].[Items] ([Status]);
    PRINT 'Added index: IX_Items_Status';
END
GO

-- ============================================================
-- 10. SEED CATEGORIES (idempotent)
-- ============================================================
IF NOT EXISTS (SELECT TOP 1 1 FROM [dbo].[Categories])
BEGIN
    SET IDENTITY_INSERT [dbo].[Categories] ON;
    INSERT INTO [dbo].[Categories] ([CategoryId], [CategoryName]) VALUES
        (1, 'Electronics'),
        (2, 'Books & Stationery'),
        (3, 'Clothing & Accessories'),
        (4, 'Keys'),
        (5, 'Bags & Backpacks'),
        (6, 'ID Cards & Documents'),
        (7, 'Glasses & Sunglasses'),
        (8, 'Other');
    SET IDENTITY_INSERT [dbo].[Categories] OFF;
    PRINT 'Seeded Categories (8 rows)';
END
GO

-- ============================================================
-- 11. SEED LOCATIONS (idempotent)
-- ============================================================
IF NOT EXISTS (SELECT TOP 1 1 FROM [dbo].[Locations])
BEGIN
    SET IDENTITY_INSERT [dbo].[Locations] ON;
    INSERT INTO [dbo].[Locations] ([LocationId], [LocationName]) VALUES
        (1,  'Faculty of Information Technology'),
        (2,  'Faculty of Allied Medical Sciences'),
        (3,  'Faculty of Physical Education'),
        (4,  'Faculty of Business'),
        (5,  'Faculty of Cosmetology'),
        (6,  'Faculty of Medicine'),
        (7,  'Faculty of Nursing'),
        (8,  'Faculty of Arts and Fine Arts'),
        (9,  'Faculty of Engineering'),
        (10, 'Arena'),
        (11, 'BLK'),
        (12, 'Top'),
        (13, 'Espresso Lab'),
        (14, 'Cart');
    SET IDENTITY_INSERT [dbo].[Locations] OFF;
    PRINT 'Seeded Locations (14 rows)';
END
GO

-- ============================================================
-- 12. ADMIN USER
--
--    No admin is seeded here: passwords are stored as salted
--    PBKDF2 hashes that SQL cannot produce. The app creates the
--    admin on first run when ADMIN_INITIAL_PASSWORD is set.
-- ============================================================

-- ============================================================
-- DONE
-- ============================================================
PRINT '==================================================';
PRINT 'AAU Lost & Found database setup (v5) completed.';
PRINT 'Tables  : Users, Categories, Locations, Items, Messages';
PRINT 'Schema  : Messages(MessageId, SenderId, ReceiverId, ItemId, MessageText, Date)';
PRINT 'FKs     : 6 constraints applied';
PRINT 'CHECKs  : ItemType IN (Lost,Found), Status IN (Pending,Claimed,Resolved)';
PRINT 'Indexes : 4 non-clustered indexes applied';
PRINT 'Admin   : created by the app from ADMIN_INITIAL_PASSWORD';
PRINT '==================================================';
GO
