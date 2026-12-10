RUNOWNIA — LAUNCHER WINDOWS x64, wydanie testowe 1.1

1. Rozpakuj ZIP do zwykłego folderu, do którego masz prawo zapisu.
   Nie uruchamiaj launchera bezpośrednio z archiwum.
2. Uruchom RunowniaLauncher.exe. Wymaga Windows x64 i .NET Framework 4.8.
3. „Graj / aktualizuj” sprawdzi podpisane wydanie, pobierze klienta i uruchomi grę.
   Pierwsze pobranie: około 283 MB. Zostaw kilka GB wolnego miejsca.
4. Klient i poprzednie instalacje są w podfolderze .runownia.
   Przenieś cały folder launchera, jeśli zmieniasz lokalizację instalacji.

Napraw — sprawdza wszystkie pliki według podpisanej listy. Poprawne kopiuje
lokalnie, a brakujące lub uszkodzone pobiera osobno. Zachowuje Config.ini.
Graj / aktualizuj również wykrywa uszkodzone zasoby, nie tylko main.exe.
Przerwij pobieranie — zachowuje pobrane dane do wznowienia następnej próby.
Poprzednia wersja — przełącza na poprzednią zachowaną instalację.
Graj bez sprawdzania — uruchamia zachowaną instalację bez pytania o nowe
wydanie; podpis manifestu i suma main.exe nadal są sprawdzane.

Config.ini jest zachowywany przy aktualizacji. Przy pierwszej instalacji
możesz umieścić swój Config.ini obok launchera, aby przejąć ustawienia.
Nie kopiuj plików EXE z innych serwerów. Przed aktualizacją zamknij grę.

Ograniczenia wersji beta:
- Pierwsza instalacja pobiera pełny ZIP; kolejne pobierają zmienione pliki.
- Aktualizacja z launchera 1.0: zamknij launcher i grę, rozpakuj nowy EXE
  obok starego, zastępując go. Zachowaj podfolder .runownia z instalacją.
- Poprzednie instalacje są zachowywane i zajmują miejsce na dysku.
- Podpis manifestu chroni wydanie gry. Sam EXE launchera nie ma jeszcze
  komercyjnego podpisu Authenticode. SmartScreen/Device Guard może go blokować.
  Nie wyłączaj zabezpieczeń: blokadę polityki musi rozwiązać jej administrator.
- Testy aktualizatora wykonano w Mono na homelabie. Uruchomienie EXE oraz gry
  na Surface zablokował Device Guard; odbiór interfejsu na Windows pozostaje.
- Nie jest to jeszcze instalator MSI/EXE ani automatyczny aktualizator serwera.

Strona i konto: https://runownia.master-homelab.pl
Pomoc: https://runownia.master-homelab.pl/contact
