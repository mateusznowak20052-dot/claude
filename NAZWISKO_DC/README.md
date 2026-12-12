# NAZWISKO_DC – charakterystyki obwodu DC (App Designer)

Pliki:
- `NAZWISKO_DC.m` – pełny kod aplikacji w formacie, który generuje App Designer (ten sam układ co `program1.mlapp`). Można go uruchomić od razu: `NAZWISKO_DC` w Command Window (plik `schemat.png` musi leżeć w tym samym folderze).
- `schemat.png` – schemat obwodu do komponentu Image (tak jak `zadanie1.jpg` w przykładzie).

Pliku `.mlapp` nie dało się wygenerować bez MATLAB-a (zawiera binarny model komponentów `appModel.mat`). Odtwarzasz go w App Designerze według tabeli poniżej i zapisujesz jako **NAZWISKO_DC.mlapp** (w miejsce NAZWISKO wpisz swoje nazwisko, App Designer sam zmieni nazwę klasy).

## Odtworzenie w App Designerze

1. `appdesigner` → **Blank App**. W Component Browser zaznacz `app.UIFigure`: Position `[100 100 1200 740]`, Name `Charakterystyki obwodu DC`.
2. Przeciągnij komponenty z tabeli. Nazwę zmieniasz w Component Browser (dwuklik), właściwości w Inspectorze. Pole numeryczne z etykietą (Edit Field (Numeric)) tworzy od razu parę `...EditFieldLabel` + `...EditField`; suwak tworzy parę `...SliderLabel` + `...Slider`.
3. Dodaj callbacki (prawy klik na komponencie → Callbacks), funkcję prywatną (Code View → Function → Private Function) i wklej kod z sekcji niżej.
4. Skopiuj `schemat.png` do folderu aplikacji i zapisz jako `NAZWISKO_DC.mlapp`.

## Lista komponentów

### Schemat i wyniki (przy elementach schematu)

| Komponent | Typ | Position | Inne właściwości |
|---|---|---|---|
| Image | Image | [20 500 640 194] | ImageSource = `schemat.png` |
| IzEditFieldLabel / IzEditField | Label / Numeric | [85 700 60 22] / [150 700 70 22] | Text `Iz [mA]`; ValueDisplayFormat `%.3f`, Editable off |
| I12EditFieldLabel / I12EditField | Label / Numeric | [225 700 65 22] / [295 700 70 22] | Text `I12 [mA]`; `%.3f`, Editable off |
| I34EditFieldLabel / I34EditField | Label / Numeric | [225 545 65 22] / [295 545 70 22] | Text `I34 [mA]`; `%.3f`, Editable off |
| U1EditFieldLabel / U1EditField | Label / Numeric | [365 625 40 22] / [408 625 60 22] | Text `U1 [V]`; `%.3f`, Editable off |
| U2EditFieldLabel / U2EditField | Label / Numeric | [490 625 40 22] / [533 625 60 22] | Text `U2 [V]`; `%.3f`, Editable off |
| U3EditFieldLabel / U3EditField | Label / Numeric | [365 535 40 22] / [408 535 60 22] | Text `U3 [V]`; `%.3f`, Editable off |
| U4EditFieldLabel / U4EditField | Label / Numeric | [490 535 40 22] / [533 535 60 22] | Text `U4 [V]`; `%.3f`, Editable off |

### Nastawy

| Komponent | Typ | Position | Limits | Value | Callback |
|---|---|---|---|---|---|
| UzSliderLabel | Label | [20 450 60 22] | – | Text `Uz [V]` | – |
| UzSlider | Slider | [100 459 380 3] | [0 30] | 12 | ValueChanged: `UzSliderValueChanged` |
| UzEditField | Numeric | [510 450 80 22] | [0 30] | 12 | ValueChanged: `UzEditFieldValueChanged` |
| R1SliderLabel | Label | [20 390 60 22] | – | Text `R1 [Ω]` | – |
| R1Slider | Slider | [100 399 380 3] | [1 1000] | 100 | `R1SliderValueChanged` |
| R1EditField | Numeric | [510 390 80 22] | [1 1000] | 100 | `R1EditFieldValueChanged` |
| R2SliderLabel | Label | [20 330 60 22] | – | Text `R2 [Ω]` | – |
| R2Slider | Slider | [100 339 380 3] | [1 1000] | 200 | `R2SliderValueChanged` |
| R2EditField | Numeric | [510 330 80 22] | [1 1000] | 200 | `R2EditFieldValueChanged` |
| R3SliderLabel | Label | [20 270 60 22] | – | Text `R3 [Ω]` | – |
| R3Slider | Slider | [100 279 380 3] | [1 1000] | 150 | `R3SliderValueChanged` |
| R3EditField | Numeric | [510 270 80 22] | [1 1000] | 150 | `R3EditFieldValueChanged` |
| R4SliderLabel | Label | [20 210 60 22] | – | Text `R4 [Ω]` | – |
| R4Slider | Slider | [100 219 380 3] | [1 1000] | 450 | `R4SliderValueChanged` |
| R4EditField | Numeric | [510 210 80 22] | [1 1000] | 450 | `R4EditFieldValueChanged` |
| UminEditFieldLabel / UminEditField | Label / Numeric | [20 150 60 22] / [90 150 80 22] | domyślne (-Inf Inf) | 0 | – |
| UmaxEditFieldLabel / UmaxEditField | Label / Numeric | [190 150 60 22] / [260 150 80 22] | domyślne (-Inf Inf) | 24 | – |

Pola `UzEditField` … `R4EditField` pokazują wartość suwaka, a wpisanie liczby (np. R4 = 150) ustawia suwak dokładnie na tę wartość. Umin/Umax mają celowo domyślne Limits, żeby zakres sprawdzał kod (komunikat `uialert`).

### Przyciski i wykresy

| Komponent | Typ | Position | Inne |
|---|---|---|---|
| ObliczButton | Button | [20 70 130 40] | Text `Oblicz`, ButtonPushed: `ObliczButtonPushed` |
| RysujButton | Button | [170 70 130 40] | Text `Rysuj`, ButtonPushed: `RysujButtonPushed` |
| ZakonczButton | Button | [320 70 130 40] | Text `Zakoncz`, ButtonPushed: `ZakonczButtonPushed` |
| UIAxes | Axes | [690 385 490 335] | Title `Prady`, XLabel `U_z [V]`, YLabel `I [mA]` |
| UIAxes2 | Axes | [690 30 490 335] | Title `Spadki napiec`, XLabel `U_z [V]`, YLabel `U [V]` |

## Kod do wklejenia

### Funkcja prywatna (Code View → Function → Private Function)

```matlab
function [Iz, I12, I34, U1, U2, U3, U4] = obliczObwod(app, Uz, R1, R2, R3, R4)
    R12 = R1 + R2;
    R34 = R3 + R4;
    Rz  = R12.*R34./(R12 + R34);

    Iz  = Uz./Rz;
    I12 = Uz./R12;
    I34 = Uz./R34;

    U1 = R1.*I12;
    U2 = R2.*I12;
    U3 = R3.*I34;
    U4 = R4.*I34;
end
```

### Oblicz

```matlab
function ObliczButtonPushed(app, event)
    Uz = app.UzSlider.Value;
    R1 = app.R1Slider.Value;
    R2 = app.R2Slider.Value;
    R3 = app.R3Slider.Value;
    R4 = app.R4Slider.Value;

    [Iz, I12, I34, U1, U2, U3, U4] = obliczObwod(app, Uz, R1, R2, R3, R4);

    app.IzEditField.Value  = Iz*1000;
    app.I12EditField.Value = I12*1000;
    app.I34EditField.Value = I34*1000;

    app.U1EditField.Value = U1;
    app.U2EditField.Value = U2;
    app.U3EditField.Value = U3;
    app.U4EditField.Value = U4;
end
```

### Rysuj

```matlab
function RysujButtonPushed(app, event)
    Umin = app.UminEditField.Value;
    Umax = app.UmaxEditField.Value;

    if ~(isfinite(Umin) && isfinite(Umax) && Umin >= 0 && Umin < Umax && Umax <= 30)
        uialert(app.UIFigure, 'Bledny zakres. Wymagane: 0 <= Umin < Umax <= 30 V.', 'Blad zakresu');
        return
    end

    R1 = app.R1Slider.Value;
    R2 = app.R2Slider.Value;
    R3 = app.R3Slider.Value;
    R4 = app.R4Slider.Value;

    Uz = linspace(Umin, Umax, 101);
    [Iz, I12, I34, U1, U2, U3, U4] = obliczObwod(app, Uz, R1, R2, R3, R4);

    % Wykres pradow [mA]
    plot(app.UIAxes, Uz, Iz*1000, '-', 'LineWidth', 2);
    hold(app.UIAxes, 'on');
    plot(app.UIAxes, Uz, I12*1000, '--', 'LineWidth', 3);
    plot(app.UIAxes, Uz, I34*1000, ':', 'LineWidth', 2);
    hold(app.UIAxes, 'off');
    xlim(app.UIAxes, [Umin Umax]);
    grid(app.UIAxes, 'on');
    title(app.UIAxes, 'Prady');
    xlabel(app.UIAxes, 'U_z [V]');
    ylabel(app.UIAxes, 'I [mA]');
    legend(app.UIAxes, 'I_z', 'I_{12}', 'I_{34}', 'Location', 'northwest');

    % Wykres spadkow napiec [V]
    plot(app.UIAxes2, Uz, U1, '-', 'LineWidth', 2);
    hold(app.UIAxes2, 'on');
    plot(app.UIAxes2, Uz, U2, '--', 'LineWidth', 2);
    plot(app.UIAxes2, Uz, U3, ':', 'LineWidth', 2);
    plot(app.UIAxes2, Uz, U4, '-.', 'LineWidth', 2);
    hold(app.UIAxes2, 'off');
    xlim(app.UIAxes2, [Umin Umax]);
    grid(app.UIAxes2, 'on');
    title(app.UIAxes2, 'Spadki napiec');
    xlabel(app.UIAxes2, 'U_z [V]');
    ylabel(app.UIAxes2, 'U [V]');
    legend(app.UIAxes2, 'U_1', 'U_2', 'U_3', 'U_4', 'Location', 'northwest');
end
```

### Suwaki ↔ pola wartości (po jednym na każdy z 5 suwaków; przykład dla R4)

```matlab
function R4SliderValueChanged(app, event)
    value = app.R4Slider.Value;
    app.R4EditField.Value = value;
end

function R4EditFieldValueChanged(app, event)
    value = app.R4EditField.Value;
    app.R4Slider.Value = value;
end
```

### Zakończ

```matlab
function ZakonczButtonPushed(app, event)
    delete(app);
end
```

## Test

| U_z [V] | I_z [mA] | I_12 [mA] | I_34 [mA] | U1 | U2 | U3 | U4 |
|---|---|---|---|---|---|---|---|
| 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 12 | 60 | 40 | 20 | 4 | 8 | 3 | 9 |
| 24 | 120 | 80 | 40 | 8 | 16 | 6 | 18 |

- Oblicz przy 12 V i punkt U_z = 12 na wykresach (0–24 V) dają te same wartości.
- Umin = 6, Umax = 18: wykresy zaczynają się dokładnie w 6 V i kończą w 18 V (`xlim`), np. I_z od 30 do 90 mA.
- R4 = 150 Ω (wpisz w pole obok suwaka) → Rysuj: I_12 (gruba kreskowana) i I_34 (kropkowana) pokrywają się, obie widoczne.
- Umin = 20, Umax = 10 → okno „Blad zakresu”, wykresy się nie zmieniają.
