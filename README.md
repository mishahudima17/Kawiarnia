# Kawiarnia

Aplikacja Windows do obsługi stolików, menu, zamówień, rachunków i płatności. Na pasku bocznym można wybrać język polski, ukraiński lub angielski. W wersji angielskiej dla produktów bez tłumaczenia widoczna jest nazwa polska.

## Pierwsze uruchomienie w Visual Studio

1. Rozpakuj projekt. Zainstaluj w Visual Studio składnik **Programowanie aplikacji klasycznych dla platformy .NET** oraz SDK .NET 9.
2. Otwórz plik **Kawiarnia.sln**. Visual Studio pobierze zależność `Microsoft.Data.SqlClient` z NuGet.
3. Naciśnij **F5**. Bez zmiennej `KAWIARNIA_SQL` aplikacja uruchamia się z przykładowymi danymi w pamięci.
4. Wybierz **Stolik 1**. Suma początkowa to **56,00 zł**. Dodaj espresso za 9,00 zł. Suma zmieni się na **65,00 zł**.
5. Wystaw rachunek, wybierz płatność i potwierdź. Stolik 1 stanie się wolny, a zamówienie pojawi się w Historii.
6. W menu wybierz **Nowa pozycja**, wpisz obie nazwy, kategorię i cenę. Zapisz, edytuj i usuń tę pozycję. Wybierz język z listy **Język** w panelu po lewej.

Tryb demonstracyjny odtwarza dane startowe przy każdym uruchomieniu. Aby zbudować wyłącznie tryb demonstracyjny bez dostępu do NuGet, uruchom polecenie `dotnet build Kawiarnia.sln -p:OfflineDemo=true` w folderze projektu.

## Uruchomienie z Microsoft SQL Server

1. Połącz się ze swoją instancją SQL Server w SQL Server Management Studio. Na nowej bazie uruchom cały plik `database/setup.sql`. Utworzy bazę `Kawiarnia`, dziesięć tabel, procedury oraz dane przykładowe.
2. Na świeżych danych otwórz i uruchom `database/tests.sql`. W wynikach powinny pojawić się suma T1 oraz komunikaty T2–T4 PASS.
3. Zamknij Visual Studio. W opcjach systemu Windows wyszukaj **Edytuj zmienne środowiskowe dla konta**. Utwórz zmienną użytkownika `KAWIARNIA_SQL`. Jako wartość podaj ciąg połączenia, podstawiając rzeczywistą nazwę lokalnej instancji:

   ```text
   Server=localhost\SQLEXPRESS;Initial Catalog=Kawiarnia;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5
   ```

   Przykład służy do lokalnego środowiska szkoleniowego z uwierzytelnianiem Windows. Parametr `TrustServerCertificate=True` pasuje do instancji lokalnej z certyfikatem bez zaufanego urzędu. Przy konfiguracji z zaufanym certyfikatem można go pominąć.
4. Otwórz rozwiązanie ponownie i naciśnij F5. W panelu pojawi się **Microsoft SQL Server**. Po ponownym uruchomieniu programu zmiany wprowadzone w trybie SQL mają pozostać zapisane.
5. Aby powrócić do danych demonstracyjnych, usuń zmienną użytkownika i uruchom Visual Studio ponownie.

W bazie działa przykładowe konto pracownika. Program prowadzi ewidencję płatności i rachunków wewnętrznych kawiarni.
