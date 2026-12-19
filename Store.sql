USE [master];
GO
IF DB_ID(N'ObuvDemo') IS NULL
    EXEC(N'CREATE DATABASE [ObuvDemo]');
GO
USE [ObuvDemo];
GO
IF DB_NAME() <> N'ObuvDemo'
    THROW 50002, N'Не удалось открыть базу ObuvDemo.', 1;
-- Schema and seed
SET XACT_ABORT ON;
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 50001, N'База уже содержит таблицы. Импорт остановлен.', 1;
BEGIN TRANSACTION;
CREATE TABLE dbo.[Role] (
    Id int NOT NULL PRIMARY KEY,
    Name nvarchar(250) NOT NULL UNIQUE
);
CREATE TABLE dbo.[Category] (
    Id int NOT NULL PRIMARY KEY,
    Name nvarchar(250) NOT NULL UNIQUE
);
CREATE TABLE dbo.[Supplier] (
    Id int NOT NULL PRIMARY KEY,
    Name nvarchar(250) NOT NULL UNIQUE
);
CREATE TABLE dbo.[Maker] (
    Id int NOT NULL PRIMARY KEY,
    Name nvarchar(250) NOT NULL UNIQUE
);
CREATE TABLE dbo.[Pickup] (
    Id int NOT NULL PRIMARY KEY,
    Name nvarchar(250) NOT NULL UNIQUE
);
CREATE TABLE dbo.[Status] (
    Id int NOT NULL PRIMARY KEY,
    Name nvarchar(250) NOT NULL UNIQUE
);
CREATE TABLE dbo.UserAccount (
    Id int NOT NULL PRIMARY KEY,
    RoleId int NOT NULL REFERENCES dbo.[Role](Id),
    FullName nvarchar(200) NOT NULL,
    Login nvarchar(150) NOT NULL UNIQUE,
    Password nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL
);
CREATE TABLE dbo.Product (
    Article nvarchar(40) NOT NULL PRIMARY KEY,
    Name nvarchar(150) NOT NULL,
    Unit nvarchar(25) NOT NULL,
    Price decimal(14,2) NOT NULL CHECK (Price > 0),
    SupplierId int NOT NULL REFERENCES dbo.Supplier(Id),
    MakerId int NOT NULL REFERENCES dbo.Maker(Id),
    CategoryId int NOT NULL REFERENCES dbo.Category(Id),
    Discount decimal(5,2) NOT NULL CHECK (Discount >= 0 AND Discount < 100),
    SizeRange nvarchar(50) NOT NULL,
    Description nvarchar(2000) NOT NULL,
    Photo nvarchar(255) NULL
);
CREATE TABLE dbo.Stock (
    Article nvarchar(40) NOT NULL REFERENCES dbo.Product(Article),
    Size int NOT NULL CHECK (Size > 0),
    Qty int NOT NULL CHECK (Qty >= 0),
    PRIMARY KEY (Article, Size)
);
CREATE TABLE dbo.Orders (
    Id int IDENTITY(1,1) PRIMARY KEY,
    Created date NULL,
    Delivery date NOT NULL,
    PickupId int NOT NULL REFERENCES dbo.Pickup(Id),
    UserId int NOT NULL REFERENCES dbo.UserAccount(Id),
    Code int NOT NULL CHECK (Code > 0),
    StatusId int NOT NULL REFERENCES dbo.Status(Id),
    CHECK (Created IS NULL OR Delivery >= Created)
);
CREATE TABLE dbo.OrderItem (
    OrderId int NOT NULL REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    Article nvarchar(40) NOT NULL REFERENCES dbo.Product(Article),
    Qty int NOT NULL CHECK (Qty > 0),
    PRIMARY KEY (OrderId, Article)
);
INSERT INTO dbo.[Role] (Id, Name) VALUES
(1, N'Администратор'),
(2, N'Менеджер'),
(3, N'Авторизированный клиент');
INSERT INTO dbo.[Category] (Id, Name) VALUES
(1, N'Женская обувь'),
(2, N'Мужская обувь');
INSERT INTO dbo.[Supplier] (Id, Name) VALUES
(1, N'Kari'),
(2, N'Обувь для вас');
INSERT INTO dbo.[Maker] (Id, Name) VALUES
(1, N'Kari'),
(2, N'Marco Tozzi'),
(3, N'Рос'),
(4, N'Rieker'),
(5, N'Alessio Nesca'),
(6, N'CROSBY');
INSERT INTO dbo.[Pickup] (Id, Name) VALUES
(1, N'Учебный город, пункт выдачи № 1'),
(2, N'Учебный город, пункт выдачи № 2'),
(3, N'Учебный город, пункт выдачи № 3'),
(4, N'Учебный город, пункт выдачи № 4'),
(5, N'Учебный город, пункт выдачи № 5'),
(6, N'Учебный город, пункт выдачи № 6'),
(7, N'Учебный город, пункт выдачи № 7'),
(8, N'Учебный город, пункт выдачи № 8'),
(9, N'Учебный город, пункт выдачи № 9'),
(10, N'Учебный город, пункт выдачи № 10'),
(11, N'Учебный город, пункт выдачи № 11'),
(12, N'Учебный город, пункт выдачи № 12'),
(13, N'Учебный город, пункт выдачи № 13'),
(14, N'Учебный город, пункт выдачи № 14'),
(15, N'Учебный город, пункт выдачи № 15'),
(16, N'Учебный город, пункт выдачи № 16'),
(17, N'Учебный город, пункт выдачи № 17'),
(18, N'Учебный город, пункт выдачи № 18'),
(19, N'Учебный город, пункт выдачи № 19'),
(20, N'Учебный город, пункт выдачи № 20'),
(21, N'Учебный город, пункт выдачи № 21'),
(22, N'Учебный город, пункт выдачи № 22'),
(23, N'Учебный город, пункт выдачи № 23'),
(24, N'Учебный город, пункт выдачи № 24'),
(25, N'Учебный город, пункт выдачи № 25'),
(26, N'Учебный город, пункт выдачи № 26'),
(27, N'Учебный город, пункт выдачи № 27'),
(28, N'Учебный город, пункт выдачи № 28'),
(29, N'Учебный город, пункт выдачи № 29'),
(30, N'Учебный город, пункт выдачи № 30'),
(31, N'Учебный город, пункт выдачи № 31'),
(32, N'Учебный город, пункт выдачи № 32'),
(33, N'Учебный город, пункт выдачи № 33'),
(34, N'Учебный город, пункт выдачи № 34'),
(35, N'Учебный город, пункт выдачи № 35'),
(36, N'Учебный город, пункт выдачи № 36');
INSERT INTO dbo.[Status] (Id, Name) VALUES
(1, N'Завершен'),
(2, N'Новый');
INSERT INTO dbo.[UserAccount] (Id, RoleId, FullName, Login, Password) VALUES
(1, 1, N'Демо Пользователь 1', N'admin', N'demo'),
(2, 1, N'Демо Пользователь 2', N'admin2', N'demo'),
(3, 1, N'Демо Пользователь 3', N'admin3', N'demo'),
(4, 2, N'Демо Пользователь 4', N'manager', N'demo'),
(5, 2, N'Демо Пользователь 5', N'manager5', N'demo'),
(6, 2, N'Демо Пользователь 6', N'manager6', N'demo'),
(7, 3, N'Демо Пользователь 7', N'client', N'demo'),
(8, 3, N'Демо Пользователь 8', N'client8', N'demo'),
(9, 3, N'Демо Пользователь 9', N'client9', N'demo'),
(10, 3, N'Демо Пользователь 10', N'client10', N'demo');
INSERT INTO dbo.[Product] (Article, Name, Unit, Price, SupplierId, MakerId, CategoryId, Discount, SizeRange, Description, Photo) VALUES
(N'А112Т4', N'Ботинки', N'шт.', 4990, 1, 1, 1, 3, N'36-41', N'Женские Ботинки демисезонные kari', N'1.png'),
(N'F635R4', N'Ботинки', N'шт.', 3244, 2, 2, 1, 2, N'36-41', N'Ботинки Marco Tozzi женские демисезонные, размер 39, цвет бежевый', N'2.png'),
(N'H782T5', N'Туфли', N'шт.', 4499, 1, 1, 2, 4, N'40-45', N'Туфли kari мужские классика MYZ21AW-450A, размер 43, цвет: черный', N'3.png'),
(N'G783F5', N'Ботинки', N'шт.', 5900, 1, 3, 2, 2, N'40-45', N'Мужские ботинки Рос-Обувь кожаные с натуральным мехом', N'4.png'),
(N'J384T6', N'Ботинки', N'шт.', 3800, 2, 4, 2, 2, N'40-45', N'B3430/14 Полуботинки мужские Rieker', N'5.png'),
(N'D572U8', N'Кроссовки', N'шт.', 4100, 2, 3, 2, 3, N'40-45', N'129615-4 Кроссовки мужские', N'6.png'),
(N'F572H7', N'Туфли', N'шт.', 2700, 1, 2, 1, 2, N'36-41', N'Туфли Marco Tozzi женские летние, размер 39, цвет черный', N'7.png'),
(N'D329H3', N'Полуботинки', N'шт.', 1890, 2, 5, 1, 4, N'36-41', N'Полуботинки Alessio Nesca женские 3-30797-47, размер 37, цвет: бордовый', N'8.png'),
(N'B320R5', N'Туфли', N'шт.', 4300, 1, 4, 1, 2, N'36-41', N'Туфли Rieker женские демисезонные, размер 41, цвет коричневый', N'9.jpg'),
(N'G432E4', N'Туфли', N'шт.', 2800, 1, 1, 1, 3, N'36-41', N'Туфли kari женские TR-YR-413017, размер 37, цвет: черный', N'10.jpg'),
(N'S213E3', N'Полуботинки', N'шт.', 2156, 2, 6, 2, 3, N'40-45', N'407700/01-01 Полуботинки мужские CROSBY', NULL),
(N'E482R4', N'Полуботинки', N'шт.', 1800, 1, 1, 1, 2, N'36-41', N'Полуботинки kari женские MYZ20S-149, размер 41, цвет: черный', NULL),
(N'S634B5', N'Кеды', N'шт.', 5500, 2, 6, 2, 3, N'40-45', N'Кеды Caprice мужские демисезонные, размер 42, цвет черный', NULL),
(N'K345R4', N'Полуботинки', N'шт.', 2100, 2, 6, 2, 2, N'40-45', N'407700/01-02 Полуботинки мужские CROSBY', NULL),
(N'O754F4', N'Туфли', N'шт.', 5400, 2, 4, 1, 4, N'36-41', N'Туфли женские демисезонные Rieker артикул 55073-68/37', NULL),
(N'G531F4', N'Ботинки', N'шт.', 6600, 1, 1, 1, 12, N'36-41', N'Ботинки женские зимние ROMER арт. 893167-01 Черный', NULL),
(N'J542F5', N'Тапочки', N'шт.', 500, 1, 1, 2, 13, N'40-45', N'Тапочки мужские Арт.70701-55-67син р.41', NULL),
(N'B431R5', N'Ботинки', N'шт.', 2700, 2, 4, 2, 2, N'40-45', N'Мужские кожаные ботинки/мужские ботинки', NULL),
(N'P764G4', N'Туфли', N'шт.', 6800, 1, 6, 1, 15, N'36-41', N'Туфли женские, ARGO, размер 38', N'11.png'),
(N'C436G5', N'Ботинки', N'шт.', 10200, 1, 5, 1, 15, N'36-41', N'Ботинки женские, ARGO, размер 40', NULL),
(N'F427R5', N'Ботинки', N'шт.', 11800, 2, 4, 1, 15, N'36-41', N'Ботинки на молнии с декоративной пряжкой FRAU', NULL),
(N'N457T5', N'Полуботинки', N'шт.', 4600, 1, 6, 1, 3, N'36-41', N'Полуботинки Ботинки черные зимние, мех', NULL),
(N'D364R4', N'Туфли', N'шт.', 12400, 1, 1, 1, 16, N'36-41', N'Туфли Luiza Belly женские Kate-lazo черные из натуральной замши', NULL),
(N'S326R5', N'Тапочки', N'шт.', 9900, 2, 6, 2, 17, N'40-45', N'Мужские кожаные тапочки "Профиль С.Дали"', NULL),
(N'L754R4', N'Полуботинки', N'шт.', 1700, 1, 1, 1, 2, N'36-41', N'Полуботинки kari женские WB2020SS-26, размер 38, цвет: черный', NULL),
(N'M542T5', N'Кроссовки', N'шт.', 2800, 2, 4, 2, 18, N'40-45', N'Кроссовки мужские TOFA', NULL),
(N'D268G5', N'Туфли', N'шт.', 4399, 2, 4, 1, 3, N'36-41', N'Туфли Rieker женские демисезонные, размер 36, цвет коричневый', NULL),
(N'T324F5', N'Сапоги', N'шт.', 4699, 1, 6, 1, 2, N'36-41', N'Сапоги замша Цвет: синий', N'12.png'),
(N'K358H6', N'Тапочки', N'шт.', 599, 1, 4, 2, 20, N'40-45', N'Тапочки мужские син р.41', NULL),
(N'H535R5', N'Ботинки', N'шт.', 2300, 2, 4, 1, 2, N'36-41', N'Женские Ботинки демисезонные', NULL);
INSERT INTO dbo.[Stock] (Article, Size, Qty) VALUES
(N'B320R5', 40, 2),
(N'B320R5', 41, 4),
(N'B431R5', 42, 5),
(N'C436G5', 39, 4),
(N'C436G5', 40, 5),
(N'D268G5', 36, 6),
(N'D268G5', 37, 6),
(N'D329H3', 37, 4),
(N'D364R4', 37, 5),
(N'D572U8', 41, 2),
(N'D572U8', 44, 4),
(N'E482R4', 40, 6),
(N'E482R4', 41, 8),
(N'F427R5', 37, 5),
(N'F427R5', 38, 6),
(N'F572H7', 38, 6),
(N'F572H7', 39, 8),
(N'F635R4', 38, 5),
(N'F635R4', 39, 8),
(N'G432E4', 37, 10),
(N'G432E4', 38, 5),
(N'G531F4', 38, 4),
(N'G531F4', 39, 5),
(N'G783F5', 41, 3),
(N'G783F5', 42, 5),
(N'H535R5', 37, 3),
(N'H535R5', 38, 4),
(N'H782T5', 42, 2),
(N'H782T5', 43, 3),
(N'J384T6', 42, 6),
(N'J384T6', 43, 10),
(N'J542F5', 41, 0),
(N'K345R4', 43, 3),
(N'K358H6', 41, 2),
(N'L754R4', 38, 7),
(N'M542T5', 42, 3),
(N'N457T5', 38, 6),
(N'N457T5', 39, 7),
(N'O754F4', 37, 9),
(N'O754F4', 38, 9),
(N'P764G4', 38, 10),
(N'P764G4', 39, 5),
(N'S213E3', 41, 3),
(N'S213E3', 42, 3),
(N'S326R5', 42, 7),
(N'S326R5', 43, 8),
(N'S634B5', 42, 0),
(N'T324F5', 38, 5),
(N'А112Т4', 37, 2),
(N'А112Т4', 38, 4);
SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.[Orders] (Id, Created, Delivery, PickupId, UserId, Code, StatusId) VALUES
(1, N'2025-02-27', N'2025-04-20', 1, 4, 101, 1),
(2, N'2022-09-28', N'2025-04-21', 11, 1, 102, 1),
(3, N'2025-03-21', N'2025-04-22', 2, 2, 103, 1),
(4, N'2025-02-20', N'2025-04-23', 11, 3, 104, 1),
(5, N'2025-03-17', N'2025-04-24', 2, 4, 105, 1),
(6, N'2025-03-01', N'2025-04-25', 15, 1, 106, 1),
(7, NULL, N'2025-04-26', 3, 2, 107, 1),
(8, N'2025-03-31', N'2025-04-27', 19, 3, 108, 2),
(9, N'2025-04-02', N'2025-04-28', 5, 4, 109, 2),
(10, N'2025-04-03', N'2025-04-29', 19, 4, 110, 2);
SET IDENTITY_INSERT dbo.Orders OFF;
INSERT INTO dbo.[OrderItem] (OrderId, Article, Qty) VALUES
(1, N'F635R4', 2),
(1, N'А112Т4', 2),
(2, N'G783F5', 1),
(2, N'H782T5', 1),
(3, N'D572U8', 10),
(3, N'J384T6', 10),
(4, N'D329H3', 4),
(4, N'F572H7', 5),
(5, N'F635R4', 2),
(5, N'А112Т4', 2),
(6, N'G783F5', 1),
(6, N'H782T5', 1),
(7, N'D572U8', 10),
(7, N'J384T6', 10),
(8, N'D329H3', 4),
(8, N'F572H7', 5),
(9, N'B320R5', 5),
(9, N'G432E4', 1),
(10, N'E482R4', 5),
(10, N'S213E3', 5);
COMMIT TRANSACTION;
