-- В SSMS подключитесь к (localdb)\MSSQLLocalDB и выполните весь скрипт.
-- При первом запуске API добавит каталог и учётную запись сотрудника.
USE [master];
GO
IF DB_ID(N'UP_Sodi_123') IS NULL
    EXEC(N'CREATE DATABASE [UP_Sodi_123]');
GO
USE [UP_Sodi_123];
GO
IF DB_NAME() <> N'UP_Sodi_123' THROW 50001, N'Проверьте выбранную базу.', 1;
SET XACT_ABORT ON;
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
BEGIN
    BEGIN TRANSACTION;
CREATE TABLE [Categories] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);

CREATE TABLE [Points] (
    [Id] int NOT NULL IDENTITY,
    [Address] nvarchar(max) NOT NULL,
    [Active] bit NOT NULL,
    CONSTRAINT [PK_Points] PRIMARY KEY ([Id])
);

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Login] nvarchar(100) NOT NULL,
    [Hash] nvarchar(max) NOT NULL,
    [Role] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);

CREATE TABLE [Products] (
    [Id] int NOT NULL IDENTITY,
    [CategoryId] int NOT NULL,
    [Name] nvarchar(max) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [Photo] nvarchar(max) NOT NULL,
    [Price] int NOT NULL,
    [Pack] int NOT NULL,
    [Stock] int NOT NULL,
    [Active] bit NOT NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Orders] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Created] datetime2 NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [PointId] int NULL,
    [Address] nvarchar(max) NULL,
    [Total] bigint NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Orders_Points_PointId] FOREIGN KEY ([PointId]) REFERENCES [Points] ([Id]),
    CONSTRAINT [FK_Orders_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Cart] (
    [UserId] int NOT NULL,
    [ProductId] int NOT NULL,
    [Quantity] int NOT NULL,
    CONSTRAINT [PK_Cart] PRIMARY KEY ([UserId], [ProductId]),
    CONSTRAINT [FK_Cart_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Cart_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Favorites] (
    [UserId] int NOT NULL,
    [ProductId] int NOT NULL,
    CONSTRAINT [PK_Favorites] PRIMARY KEY ([UserId], [ProductId]),
    CONSTRAINT [FK_Favorites_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Favorites_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Reviews] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [ProductId] int NOT NULL,
    [Text] nvarchar(max) NOT NULL,
    [Stars] int NOT NULL,
    CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Reviews_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Reviews_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Lines] (
    [OrderId] int NOT NULL,
    [ProductId] int NOT NULL,
    [Title] nvarchar(max) NOT NULL,
    [Price] int NOT NULL,
    [Quantity] int NOT NULL,
    CONSTRAINT [PK_Lines] PRIMARY KEY ([OrderId], [ProductId]),
    CONSTRAINT [FK_Lines_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Lines_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Cart_ProductId] ON [Cart] ([ProductId]);

CREATE INDEX [IX_Favorites_ProductId] ON [Favorites] ([ProductId]);

CREATE INDEX [IX_Lines_ProductId] ON [Lines] ([ProductId]);

CREATE INDEX [IX_Orders_PointId] ON [Orders] ([PointId]);

CREATE INDEX [IX_Orders_UserId] ON [Orders] ([UserId]);

CREATE INDEX [IX_Products_CategoryId] ON [Products] ([CategoryId]);

CREATE INDEX [IX_Reviews_ProductId] ON [Reviews] ([ProductId]);

CREATE UNIQUE INDEX [IX_Reviews_UserId_ProductId] ON [Reviews] ([UserId], [ProductId]);

CREATE UNIQUE INDEX [IX_Users_Login] ON [Users] ([Login]);

    COMMIT TRANSACTION;
END
ELSE
    PRINT N'В базе уже есть таблицы. Изменения не внесены.';
GO
SELECT name AS [Таблица] FROM sys.tables WHERE is_ms_shipped = 0 ORDER BY name;
GO