# Lab 3 - WPF: Gra w życie (Conway)

Adam Sieheń

Nr albumu: 38242

ININ4(hybryda) PR1.1 (dla różnic programowych)

RealRP – Programowanie .NET – z_sem3_TGoluch

WSB Merito Gdańsk

Gra w życie to klasyczny automat komórkowy opracowany w 1970 r. przez brytyjskiego matematyka Johna Hortona Conwaya. Rozgrywa się na kwadratowej siatce, w której każda komórka jest żywa albo martwa, a jej los w następnym kroku zależy od liczby żywych sąsiadów:

Każda komórka jest żywa albo martwa. W każdym kroku zliczamy 8 jej sąsiadów. Żywa komórka przeżywa, gdy ma 2 lub 3 żywych sąsiadów; w przeciwnym razie umiera. Martwa komórka ożywa, gdy ma dokładnie 3 żywych sąsiadów..

Niniejsza aplikacja w WPF (.NET 10) implementuje te reguły. Główna logika znajduje się w dwóch plikach (`MainWindow.xaml` + `MainWindow.xaml.cs`).

---

## 1. Struktura projektu

Katalog `ConwayLifeWpf/` zawiera cały projekt:

- `App.xaml` i `App.xaml.cs` - punkt startowy aplikacji (ustawia `StartupUri` na główne okno),
- `MainWindow.xaml` - interfejs użytkownika wraz ze stylami i animacją,
- `MainWindow.xaml.cs` - cała logika: plansza, symulacja, rysowanie planszy oraz zapis/odczyt pliku,
- `ConwayLifeWpf.csproj` - plik projektu .NET 10 z włączoną opcją `AllowUnsafeBlocks`,
- `start-app.ps1` - pomocniczy skrypt PowerShell, który buduje projekt i uruchamia plik EXE.

---

## 2. Uruchomienie

W katalogu głównym rozwiązania:

```powershell
.\ConwayLifeWpf\start-app.ps1
```

Skrypt: zamyka stare instancje, kompiluje projekt i uruchamia EXE.

Alternatywnie:

```powershell
dotnet run --project ConwayLifeWpf\ConwayLifeWpf.csproj
```

Można też uruchomić aplikację z gotowego pliku .exe (po wcześniejszym zbudowaniu):

```
.\ConwayLifeWpf\bin\Debug\net10.0-windows\ConwayLifeWpf.exe
```

## 4. Realizacja wymagań z polecenia

Wszystkie funkcje są dostępne w panelu sterującym na górze okna.

Domyślnie tworzona jest plansza 100x100, a pola "Wiersze" i "Kolumny" pozwalają zmienić ten rozmiar (przycisk "Utworz" -> `OnCreate`). Stan komórek można edytować myszą: pojedyncze kliknięcie zmienia stan komórki (`OnBoardMouseDown`), a przeciąganie z wciśniętym lewym przyciskiem maluje kolejne żywe komórki (`OnBoardMouseMove`). Przyciski "Wyczysc" i "Losuj" obsługiwane są odpowiednio przez `OnClear` i `OnRandom`.

Zapis i odczyt stanu gry realizują metody `OnSave` i `OnLoad`. Używam standardowych dialogów `Microsoft.Win32.SaveFileDialog` i `OpenFileDialog`, a sam plik zapisywany jest w formacie JSON za pomocą `System.Text.Json`. W pliku znajdują się wymiary planszy, statystyki oraz spłaszczona tablica `bool[]` z aktualnym stanem komórek.

Symulację można przesuwać po jednym kroku (przycisk "Krok" -> `Step()`) albo uruchomić ciągle przyciskiem "Start/Pauza" (`OnToggleRun`). Animacja jest oparta o `DispatcherTimer`, który w każdym `Tick` woła `Step()`. Suwak "Predkosc (ms)" o zakresie 30-1000 ms steruje wartością `_timer.Interval` poprzez `OnSpeedChanged`.

Statystyki liczone od początku symulacji - liczba pokoleń, liczba aktualnie żywych komórek oraz łączne sumy narodzin i zgonów - są aktualizowane w `Step()` i odrysowywane na ekranie przez `UpdateStats()`.

Prezentację planszy można zmieniać trzema rozwijanymi listami:

- "Zoom" przełącza wielkość komórki między 6 a 14 pikselami (`_cellSize`). Po zmianie odtwarzana jest `WriteableBitmap` o nowym rozmiarze w metodzie `CreateBoardKeepState`.
- "Ksztalt" pozwala wybrać kwadrat (wypełniający całą komórkę) lub kółko, które w trakcie rysowania sprawdzane jest testem `dx² + dy² <= r²` względem środka komórki.
- "Kolor" zmienia kolor żywych komórek; nazwa koloru jest konwertowana przez `ColorConverter.ConvertFromString`, a wynik trafia do pola `_aliveColor` w formacie 32-bitowym BGRA.

---

## 5. Wymagane elementy WPF

Wszystkie wymagane elementy znajdują się w pliku `MainWindow.xaml`.

W zasobach okna zdefiniowane są dwa **style**: `Card` (biała karta z zaokrąglonymi rogami użyta jako tło sekcji) oraz `PrimaryButton` (zielony przycisk używany w panelu sterującym). Wewnątrz stylu `PrimaryButton` znajduje się **ControlTemplate**, który zastępuje domyślny wygląd `Button` zaokrągloną `Border` z `ContentPresenter` w środku. W tym samym szablonie zdefiniowane są dwa **trigger'y**: `IsMouseOver = True` (przycisk ciemnieje przy najechaniu myszą) i `IsPressed = True` (kolejne, jeszcze ciemniejsze tło w trakcie kliknięcia).

**Animacja (Storyboard)** jest tworzona programowo w metodzie `StartTimer()`. Jest to `DoubleAnimation` działająca na właściwości `Opacity` zielonego badge'a z napisem "RUNNING", z `AutoReverse = true` i `RepeatBehavior = Forever`, dzięki czemu badge pulsuje, kiedy symulacja jest uruchomiona. Animacja jest zatrzymywana w metodzie `StopTimer()`.

---

## 6. Wydajność - `WriteableBitmap`

Plansza nie składa się z 10 000 osobnych kontrolek (`Button`/`Rectangle`). Zamiast tego używany jest jeden `WriteableBitmap` o rozmiarze `cols * cellSize × rows * cellSize` pikseli. W metodzie `Redraw()`:

1. blokowany jest bufor (`_bitmap.Lock()`),
2. przez `unsafe` wskaźnik `uint*` wpisywane są kolory pikseli BGRA bezpośrednio do `BackBuffer`,
3. zgłaszany jest zmieniony region (`AddDirtyRect`),
4. bufor jest zwalniany (`_bitmap.Unlock()`).

`Image` ma ustawione `RenderOptions.BitmapScalingMode="NearestNeighbor"` i `EdgeMode="Aliased"`, dzięki czemu piksele pozostają ostre.

Tryb "Kolko" jest realizowany w tej samej pętli przez test `dx²+dy² ≤ r²` względem środka komórki.

Dzięki temu plansza 100×100 odświeża się płynnie nawet co kilkadziesiąt milisekund.

---

## 7. Najważniejsze fragmenty kodu

**Krok symulacji** - `MainWindow.xaml.cs` → `Step()`:
- podwójny bufor `_board` / `_next`,
- ręczne zliczanie sąsiadów (bez kosztownego `%`),
- aktualizacja liczników `born`, `died`, `alive`,
- zamiana buforów: `(_board, _next) = (n, b);`.

**Renderowanie** - `Redraw()`:
- `WriteableBitmap` w formacie Bgra32,
- jeden zapis na piksel z pojedynczego `uint` koloru,
- sekcja `unsafe` ograniczona do jednej metody.

**Animacja Storyboard** - `StartTimer()`:
- `DoubleAnimation` ustawiana programowo na `Opacity` elementu `RunBadge`.

---

## 8. Zrzuty ekranów

1. Okno tuż po uruchomieniu (pusta plansza 100×100, badge "PAUZA" szary).
![alt text](images/image.png)
2. Po kliknięciu "Losuj" z ustawionym kolorem `Tomato`.
![alt text](images/image-1.png)
3. W trakcie symulacji (po "Start") badge "RUNNING" jest zielony, statystyki rosną.
![alt text](images/image-2.png)
![alt text](images/image-3.png)
Zmiana koloru w trakcie symulacji:
![alt text](images/image-4.png)
![alt text](images/image-5.png)
4. Zoom = `Duze`, Ksztalt = `Kolko`.
![alt text](images/image-6.png)
![alt text](images/image-7.png)
![alt text](images/image-8.png)
5. Okno dialogowe "Zapisz" / "Wczytaj" (`SaveFileDialog`).
Zapisz:
![alt text](images/image-9.png)
Wczytaj:
![alt text](images/image-10.png)
![alt text](images/image-11.png)
6. Ręcznie narysowany "glider" po kilku krokach.
![alt text](images/image-12.png)
![alt text](images/image-13.png)
7. Przycisk z najechaną myszą (ciemniejszy zielony) - `Trigger IsMouseOver` w `ControlTemplate`.
![alt text](images/image-14.png)

## 9. Wymagania techniczne

- Windows 10/11,
- .NET 10 SDK,
- Visual Studio 2022 / VS Code z C# Dev Kit lub samo `dotnet` CLI.
