# Stół warsztatowy – złożenie Autodesk Inventor (.iam)

![podgląd](podglad.png)

## Zawartość

| Plik | Co to jest |
|---|---|
| `StolWarsztatowy_iLogic.vb` | **Reguła iLogic.** W Inventorze buduje wszystkie części `.ipt`, pobiera kształtowniki z Content Center i tworzy złożenie `Stol_warsztatowy.iam` z wiązaniami. |
| `Stol_warsztatowy_podglad.step` | Podgląd geometrii (STEP, 25 brył). Otwiera się od razu w Inventorze (Otwórz → plik STEP), ale **nie ma** w nim Content Center ani wiązań, więc nie nadaje się do oddania jako zadanie. |
| `generuj_step.py` | Skrypt CadQuery, z którego powstał plik STEP. |

## Jak wygenerować złożenie w Inventorze (ok. 1–3 min)

1. Uruchom Inventor i otwórz dowolny dokument, np. nowe puste złożenie (*Standard (mm).iam*).
2. Wstążka **Zarządzanie → iLogic → Przeglądarka iLogic** → karta **Reguły zewnętrzne**.
3. PPM → **Dodaj regułę zewnętrzną** → wskaż `StolWarsztatowy_iLogic.vb`.
4. PPM na regule → **Uruchom**. Podaj folder docelowy (domyślnie `Dokumenty\StolWarsztatowy`).
5. Na końcu pojawi się raport z listą części, liczbą wiązań i informacją, czy kształtowniki pochodzą z Content Center.

> Najlepiej ustaw wcześniej projekt (.ipj) wskazujący na folder docelowy. Inaczej Inventor przy ponownym otwarciu może ostrzec, że pliki leżą poza przestrzenią roboczą.
> Content Center musi być skonfigurowane w projekcie (biblioteki *Inventor ISO* / *Inventor DIN*). Gdy nie jest, reguła utworzy równoważne profile parametryczne z parametrem `Dlugosc_L` i zapisze to w raporcie.

## Konstrukcja (wymiary w mm)

| Element | Wykonanie | Szt. |
|---|---|---|
| Blat | sklejka bukowa 1500×750×40, narożniki R10, fazka 2 | 1 |
| Rama blatu (podłużnice) | **CC: EN 10219-2 rura kwadratowa 50×50×3**, L=1440 | 2 |
| Rama blatu (poprzeczki) | CC: 50×50×3, L=590 (lewa, prawa, środkowa) | 3 |
| Nogi | CC: 50×50×3, L=804 | 4 |
| Stopki nóg (zakończenie) | blacha 80×80×6, R8, otwór Ø13 pod stopkę M12 | 4 |
| Rozpórki boczne | CC: 40×40×3, L=590, na wys. 150 | 2 |
| Rozpórka tylna | CC: 40×40×3, L=1340 | 1 |
| Słupki fartucha | CC: 40×40×3, L=1200, przykręcone z tyłu nóg | 2 |
| Zaślepki słupków (zakończenie) | tworzywo ABS 40×40 z czopem | 2 |
| Fartuch | blacha 2 mm, 1500×700, ranty 20 mm, perforacja 10×10 co 38 mm (37×16 otworów) pod haczyki i półeczki na narzędzia, 4 otwory montażowe Ø9 | 1 |
| Kontener podblatowy | blacha 1,5, 480×580×560, otwarty z przodu, listwy pod półki | 1 |
| Półki kontenera | blacha 1,5 z rantem 20 mm | 2 |

Wysokość robocza to 900 mm, a górna krawędź fartucha jest na 1620 mm.

## Wykorzystane funkcje Inventora

- **Content Center:** elementy niestandardowe (*custom*) z długością dopasowaną do konstrukcji (kolumna długości rodziny, sprawdzana i w razie potrzeby poprawiana parametrem).
- **Wyciągnięcie** (dodanie, wycięcie *przez wszystko*), **Skorupa** (kontener z usuniętą ścianą przednią), **Wzór prostokątny** (perforacja fartucha), **Zaokrąglenie**, **Fazowanie**, płaszczyzny konstrukcyjne odsunięte, parametr użytkownika.
- **Materiały** (stal, buk, ABS) i **iProperties** (numer części i opis), więc BOM wypełnia się sam.
- **Wiązania złożenia:** każda część ma 3 wiązania płaszczyznowe, co daje ok. 75 wiązań. Gdzie elementy się stykają, wiązania łączą części ze sobą (Zestawienie/Mate: noga ze stopką, rama z nogą, blat z ramą, słupek z nogą, fartuch ze słupkami, kontener z blatem; Wyrównanie/Flush: lica ramy z licami nóg). Pozostałe położenia ustalają nazwane płaszczyzny złożenia `PL_X_…`, `PL_Y_…`, `PL_Z_…`. Przesunięcie takiej płaszczyzny przesuwa element, np. wysokość rozpórek albo półek.

## Zmiana wymiarów

Parametry stoją na początku reguły (`H_STOL`, `BLAT_X`, `BLAT_Y`, `P_RAMA`, `S_ROZ`, `Z_ROZ`, `FART_H` …). Po zmianie wystarczy uruchomić regułę ponownie, a długości kształtowników przeliczą się same.

## Możliwe rozszerzenia (ręcznie w Inventorze)

- Ramę blatu można przebudować w **Generatorze ram** (Frame Generator) z narożnikami ciętymi pod 45° (*Ucięcie pod kątem*).
- Półeczki na narzędzia można zawiesić na perforacji fartucha.
