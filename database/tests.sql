-- Uruchom po setup.sql na bazie demonstracyjnej, przed zmianą danych w aplikacji.
USE Kawiarnia;
GO

-- T1. Odczyt pozycji i sumy zamówienia stolika 1.
-- Oczekiwany wynik: Cappuccino, herbata, sernik; suma 56,00 zł.
SELECT o.Id, l.NamePl, l.Quantity, l.UnitPrice,
       SUM(l.Quantity*l.UnitPrice) OVER (PARTITION BY o.Id) AS OrderTotal
FROM dbo.Orders o
JOIN dbo.OrderLines l ON l.OrderId=o.Id
WHERE o.TableId=1 AND o.ClosedAt IS NULL
ORDER BY l.NamePl;
GO

-- T2. Dodanie dwóch espresso i usunięcie jednej sztuki na wolnym stoliku.
-- Oczekiwany wynik: 1 sztuka za 9,00 zł. ROLLBACK usuwa zmiany danych testowych.
BEGIN TRANSACTION;
BEGIN TRY
    EXEC dbo.ChangeOrderLine 2,1,1;
    EXEC dbo.ChangeOrderLine 2,1,1;
    EXEC dbo.ChangeOrderLine 2,1,-1;
    DECLARE @Quantity int, @Amount decimal(10,2);
    SELECT @Quantity=l.Quantity,@Amount=l.UnitPrice*l.Quantity
    FROM dbo.Orders o JOIN dbo.OrderLines l ON l.OrderId=o.Id
    WHERE o.TableId=2 AND o.ClosedAt IS NULL AND l.ProductId=1;
    IF ISNULL(@Quantity,0)<>1 OR ISNULL(@Amount,0)<>9 THROW 50100, 'T2 FAIL', 1;
    SELECT 'T2 PASS' AS Result, @Quantity AS Quantity, @Amount AS Amount;
    ROLLBACK;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO

-- T3. Próba zapisu ilości 0. CHECK powinien odrzucić zmianę (błąd 547).
BEGIN TRANSACTION;
BEGIN TRY
    UPDATE dbo.OrderLines SET Quantity=0
    WHERE OrderId=(SELECT Id FROM dbo.Orders WHERE TableId=1 AND ClosedAt IS NULL);
    THROW 50101, 'T3 FAIL: ograniczenie nie odrzucilo zapisu', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>547 THROW;
    SELECT 'T3 PASS' AS Result, ERROR_NUMBER() AS ConstraintError, ERROR_MESSAGE() AS Details;
END CATCH;
GO

-- T4. Wystawienie rachunku i opłacenie go kartą. Wynik: jedna płatność,
-- rachunek 9,00 zł oraz uzupełnione ClosedAt. Dane testowe zostaną wycofane.
BEGIN TRANSACTION;
BEGIN TRY
    EXEC dbo.ChangeOrderLine 2,1,1;
    DECLARE @Id int=(SELECT Id FROM dbo.Orders WHERE TableId=2 AND ClosedAt IS NULL);
    EXEC dbo.IssueBill @Id;
    EXEC dbo.PayBill @Id,2;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.Orders o JOIN dbo.Bills b ON b.OrderId=o.Id JOIN dbo.Payments p ON p.BillId=b.Id
        WHERE o.Id=@Id AND o.ClosedAt IS NOT NULL AND b.Total=9 AND p.MethodId=2
    ) THROW 50102, 'T4 FAIL', 1;
    SELECT 'T4 PASS' AS Result, o.ClosedAt, b.Total, p.MethodId
    FROM dbo.Orders o JOIN dbo.Bills b ON b.OrderId=o.Id JOIN dbo.Payments p ON p.BillId=b.Id WHERE o.Id=@Id;
    ROLLBACK;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
