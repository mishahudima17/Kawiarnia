-- Uruchom cały plik w SSMS. Skrypt tworzy bazę Kawiarnia.
USE master;
GO
IF DB_ID(N'Kawiarnia') IS NULL EXEC(N'CREATE DATABASE Kawiarnia;');
GO
ALTER DATABASE Kawiarnia SET ALLOW_SNAPSHOT_ISOLATION ON;
GO
USE Kawiarnia;
GO
-- Uruchamiaj na nowej bazie. Ponowne odtworzenie wymaga osobnej pustej bazy.
CREATE TABLE dbo.Rooms (
    Id int IDENTITY PRIMARY KEY,
    Name nvarchar(60) NOT NULL UNIQUE
);
CREATE TABLE dbo.CafeTables (
    Id int IDENTITY PRIMARY KEY,
    RoomId int NOT NULL REFERENCES dbo.Rooms(Id),
    Seats int NOT NULL CHECK (Seats BETWEEN 1 AND 20)
);
CREATE TABLE dbo.Employees (
    Id int IDENTITY PRIMARY KEY,
    DisplayName nvarchar(100) NOT NULL
);
CREATE TABLE dbo.Categories (
    Id int IDENTITY PRIMARY KEY,
    NamePl nvarchar(60) NOT NULL UNIQUE,
    NameUk nvarchar(60) NOT NULL,
    IsDrink bit NOT NULL
);
CREATE TABLE dbo.Products (
    Id int IDENTITY PRIMARY KEY,
    CategoryId int NOT NULL REFERENCES dbo.Categories(Id),
    NamePl nvarchar(100) NOT NULL CHECK (LEN(LTRIM(RTRIM(NamePl))) > 0),
    NameUk nvarchar(100) NOT NULL CHECK (LEN(LTRIM(RTRIM(NameUk))) > 0),
    Price decimal(10,2) NOT NULL CHECK (Price BETWEEN 0.01 AND 10000),
    Active bit NOT NULL DEFAULT (1)
);
CREATE TABLE dbo.Orders (
    Id int IDENTITY(1048,1) PRIMARY KEY,
    TableId int NOT NULL REFERENCES dbo.CafeTables(Id),
    EmployeeId int NOT NULL REFERENCES dbo.Employees(Id),
    OpenedAt datetime2(0) NOT NULL DEFAULT SYSDATETIME(),
    ClosedAt datetime2(0) NULL,
    CHECK (ClosedAt IS NULL OR ClosedAt >= OpenedAt)
);
CREATE UNIQUE INDEX UX_Orders_OpenTable ON dbo.Orders(TableId) WHERE ClosedAt IS NULL;
CREATE TABLE dbo.OrderLines (
    OrderId int NOT NULL REFERENCES dbo.Orders(Id),
    ProductId int NOT NULL REFERENCES dbo.Products(Id),
    NamePl nvarchar(100) NOT NULL,
    NameUk nvarchar(100) NOT NULL,
    Quantity int NOT NULL CHECK (Quantity BETWEEN 1 AND 999),
    UnitPrice decimal(10,2) NOT NULL CHECK (UnitPrice BETWEEN 0.01 AND 10000),
    PRIMARY KEY (OrderId, ProductId)
);
CREATE TABLE dbo.Bills (
    Id int IDENTITY PRIMARY KEY,
    OrderId int NOT NULL UNIQUE REFERENCES dbo.Orders(Id),
    IssuedAt datetime2(0) NOT NULL DEFAULT SYSDATETIME(),
    Total decimal(16,2) NOT NULL CHECK (Total > 0)
);
CREATE TABLE dbo.PaymentMethods (
    Id int IDENTITY PRIMARY KEY,
    NamePl nvarchar(40) NOT NULL UNIQUE,
    NameUk nvarchar(40) NOT NULL
);
CREATE TABLE dbo.Payments (
    Id int IDENTITY PRIMARY KEY,
    BillId int NOT NULL UNIQUE REFERENCES dbo.Bills(Id),
    MethodId int NOT NULL REFERENCES dbo.PaymentMethods(Id),
    PaidAt datetime2(0) NOT NULL DEFAULT SYSDATETIME()
);
GO
CREATE OR ALTER PROCEDURE dbo.ChangeOrderLine @TableId int, @ProductId int, @Delta int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @Delta IS NULL OR @Delta NOT IN (-1, 1) THROW 50000, 'INVALID_DELTA', 1;
    BEGIN TRANSACTION;
    DECLARE @TableLock int;
    SELECT @TableLock=Id FROM dbo.CafeTables WITH (UPDLOCK,HOLDLOCK) WHERE Id=@TableId;
    IF @TableLock IS NULL THROW 50001, 'TABLE_NOT_FOUND', 1;
    DECLARE @OrderId int, @Quantity int;
    SELECT @OrderId=Id FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE TableId=@TableId AND ClosedAt IS NULL;
    IF EXISTS (SELECT 1 FROM dbo.Bills WHERE OrderId=@OrderId) THROW 50002, 'ORDER_LOCKED', 1;
    DECLARE @NamePl nvarchar(100), @NameUk nvarchar(100), @Price decimal(10,2);
    IF @Delta=1
    BEGIN
        SELECT @NamePl=NamePl,@NameUk=NameUk,@Price=Price FROM dbo.Products WITH (UPDLOCK,HOLDLOCK) WHERE Id=@ProductId AND Active=1;
        IF @Price IS NULL THROW 50003, 'PRODUCT_UNAVAILABLE', 1;
        IF @OrderId IS NULL
        BEGIN
            INSERT dbo.Orders(TableId,EmployeeId) VALUES(@TableId,1);
            SET @OrderId=CONVERT(int,SCOPE_IDENTITY());
        END;
    END;
    SELECT @Quantity=Quantity FROM dbo.OrderLines WHERE OrderId=@OrderId AND ProductId=@ProductId;
    IF @Delta=1 AND @Quantity=999 THROW 50004, 'QUANTITY_LIMIT', 1;
    IF @Quantity IS NULL AND @Delta=1
        INSERT dbo.OrderLines(OrderId,ProductId,NamePl,NameUk,Quantity,UnitPrice)
        VALUES(@OrderId,@ProductId,@NamePl,@NameUk,1,@Price);
    ELSE IF @Quantity=1 AND @Delta=-1
        DELETE FROM dbo.OrderLines WHERE OrderId=@OrderId AND ProductId=@ProductId;
    ELSE IF @Quantity IS NOT NULL
        UPDATE dbo.OrderLines SET Quantity=Quantity+@Delta WHERE OrderId=@OrderId AND ProductId=@ProductId;
    IF @Delta=-1 AND NOT EXISTS (SELECT 1 FROM dbo.OrderLines WHERE OrderId=@OrderId)
        DELETE FROM dbo.Orders WHERE Id=@OrderId;
    COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.IssueBill @OrderId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @Open int, @Total decimal(16,2);
    SELECT @Open=Id FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE Id=@OrderId AND ClosedAt IS NULL;
    IF @Open IS NULL OR EXISTS (SELECT 1 FROM dbo.Bills WHERE OrderId=@OrderId) THROW 50002, 'ORDER_LOCKED', 1;
    SELECT @Total=SUM(Quantity*UnitPrice) FROM dbo.OrderLines WHERE OrderId=@OrderId;
    IF @Total IS NULL THROW 50002, 'ORDER_LOCKED', 1;
    INSERT dbo.Bills(OrderId,Total) VALUES(@OrderId,@Total);
    COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.PayBill @OrderId int, @MethodId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @Open int, @BillId int, @Now datetime2(0)=SYSDATETIME();
    SELECT @Open=Id FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE Id=@OrderId AND ClosedAt IS NULL;
    SELECT @BillId=Id FROM dbo.Bills WHERE OrderId=@OrderId;
    IF @Open IS NULL OR @BillId IS NULL THROW 50002, 'ORDER_LOCKED', 1;
    INSERT dbo.Payments(BillId,MethodId,PaidAt) VALUES(@BillId,@MethodId,@Now);
    UPDATE dbo.Orders SET ClosedAt=@Now WHERE Id=@OrderId;
    COMMIT;
END;
GO
CREATE OR ALTER PROCEDURE dbo.SaveProduct
    @Id int, @CategoryId int, @NamePl nvarchar(100), @NameUk nvarchar(100), @Price decimal(10,2), @Active bit
AS
BEGIN
    SET NOCOUNT ON;
    IF @Id=0
        INSERT dbo.Products(CategoryId,NamePl,NameUk,Price,Active) VALUES(@CategoryId,@NamePl,@NameUk,@Price,@Active);
    ELSE
        UPDATE dbo.Products SET CategoryId=@CategoryId,NamePl=@NamePl,NameUk=@NameUk,Price=@Price,Active=@Active WHERE Id=@Id;
END;
GO
CREATE OR ALTER PROCEDURE dbo.DeleteProduct @Id int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
    DECLARE @Lock int, @Deleted bit;
    SELECT @Lock=Id FROM dbo.Products WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id;
    IF EXISTS (SELECT 1 FROM dbo.OrderLines WHERE ProductId=@Id)
    BEGIN
        UPDATE dbo.Products SET Active=0 WHERE Id=@Id;
        SET @Deleted=0;
    END
    ELSE
    BEGIN
        DELETE dbo.Products WHERE Id=@Id;
        SET @Deleted=1;
    END;
    COMMIT;
    SELECT @Deleted;
END;
GO
INSERT dbo.Rooms(Name) VALUES (N'Sala główna'),(N'Taras');
INSERT dbo.CafeTables(RoomId,Seats) VALUES (1,4),(1,4),(1,2),(1,4),(1,4),(1,2),(2,4),(2,4),(2,2);
INSERT dbo.Employees(DisplayName) VALUES (N'Pracownik demonstracyjny');
INSERT dbo.Categories(NamePl,NameUk,IsDrink)
VALUES (N'Kawa',N'Кава',1),(N'Napoje',N'Напої',1),(N'Desery',N'Десерти',0);
INSERT dbo.Products(CategoryId,NamePl,NameUk,Price) VALUES
(1,N'Espresso',N'Еспресо',9),(1,N'Cappuccino',N'Капучино',14),(1,N'Latte',N'Лате',16),
(2,N'Herbata miętowa',N'М’ятний чай',12),(3,N'Sernik',N'Сирник',16),(3,N'Szarlotka',N'Яблучний пиріг',15);
INSERT dbo.PaymentMethods(NamePl,NameUk) VALUES (N'Gotówka',N'Готівка'),(N'Karta',N'Картка');
EXEC dbo.ChangeOrderLine 1,2,1;
EXEC dbo.ChangeOrderLine 1,2,1;
EXEC dbo.ChangeOrderLine 1,5,1;
EXEC dbo.ChangeOrderLine 1,4,1;
EXEC dbo.ChangeOrderLine 4,1,1;
EXEC dbo.ChangeOrderLine 8,3,1;
GO
