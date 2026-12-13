' ==============================================================================
'  STÓŁ WARSZTATOWY – generator złożenia (.iam) dla Autodesk Inventor
'  Reguła iLogic (VB.NET). Inventor 2019 lub nowszy (testowana składnia API 2020+).
'
'  Co robi reguła:
'   1. Modeluje części własne (.ipt): Blat, Stopka, Zaślepka, Kontener (shell),
'      Półka kontenera, Fartuch perforowany (wzór prostokątny otworów).
'   2. Wstawia kształtowniki z biblioteki Content Center
'      (EN 10219-2, rura kwadratowa 50x50x3 i 40x40x3) jako elementy
'      niestandardowe (custom) z długością dopasowaną do konstrukcji.
'      Jeżeli biblioteka CC jest niedostępna – tworzy równoważny profil
'      parametryczny (parametr użytkownika Dlugosc_L), żeby złożenie powstało.
'   3. Tworzy złożenie Stol_warsztatowy.iam, rozmieszcza elementy i ustala je
'      wiązaniami (Zestawienie/Mate, Wyrównanie/Flush) względem sąsiednich
'      części oraz nazwanych płaszczyzn konstrukcyjnych złożenia.
'
'  Uruchomienie: Zarządzanie > iLogic > Przeglądarka iLogic > Reguły zewnętrzne >
'  (PPM) Dodaj regułę zewnętrzną > wskaż ten plik > (PPM) Uruchom.
'  Wymaga otwartego dowolnego dokumentu (np. nowego pustego złożenia).
' ==============================================================================
Imports System.IO
Imports System.Collections.Generic
Imports System.Globalization

' ---------------- PARAMETRY GŁÓWNE [mm] ----------------
Const H_STOL As Double = 900        ' wysokość górnej powierzchni blatu nad podłogą
Const BLAT_X As Double = 1500       ' długość blatu
Const BLAT_Y As Double = 750        ' głębokość blatu
Const T_BLAT As Double = 40         ' grubość blatu (sklejka bukowa)
Const NAD_X As Double = 30          ' wysunięcie blatu poza ramę – lewo/prawo
Const NAD_Y As Double = 60          ' wysunięcie blatu poza ramę – z przodu (z tyłu 0)
Const P_RAMA As Double = 50         ' rura kwadratowa ramy i nóg 50x50x3
Const S_ROZ As Double = 40          ' rura kwadratowa rozpórek i słupków 40x40x3
Const T_RURA As Double = 3          ' grubość ścianki
Const T_STOPKA As Double = 6        ' grubość stopki nogi
Const A_STOPKA As Double = 80       ' wymiar stopki
Const Z_ROZ As Double = 150         ' wysokość dolnej krawędzi rozpórek
Const FART_H As Double = 700        ' wysokość fartucha
Const FART_Z As Double = 920        ' dolna krawędź fartucha nad podłogą
Const SLUP_Z As Double = 450        ' dolny koniec słupka fartucha
Const SLUP_L As Double = 1200       ' długość słupka fartucha
Const KONT_X As Double = 480        ' kontener: szerokość
Const KONT_Y As Double = 580        ' kontener: głębokość
Const KONT_H As Double = 560        ' kontener: wysokość
Const T_BLACHA As Double = 1.5      ' grubość blachy kontenera i półek

Private oApp As Inventor.Application
Private oTG As TransientGeometry
Private folder As String
Private asmDef As AssemblyComponentDefinition
Private planeCache As New Dictionary(Of String, WorkPlane)
Private ccFamilies As List(Of ContentFamily) = Nothing
Private rep As New System.Text.StringBuilder
Private nConstr As Integer = 0
Private inv As CultureInfo = CultureInfo.InvariantCulture

Sub Main()
	oApp = ThisApplication
	oTG = oApp.TransientGeometry
	Dim defFolder As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "StolWarsztatowy")
	folder = InputBox("Folder, w którym zostaną zapisane pliki .ipt i .iam" & vbCrLf & _
		"(zamknij wcześniej wygenerowane pliki, jeśli są otwarte):", "Stół warsztatowy – generator", defFolder)
	If String.IsNullOrWhiteSpace(folder) Then Return
	Directory.CreateDirectory(folder)

	Dim silent As Boolean = oApp.SilentOperation
	Try
		oApp.SilentOperation = True
		BuildAll()
	Catch ex As Exception
		oApp.SilentOperation = silent
		MessageBox.Show("Błąd: " & ex.Message & vbCrLf & vbCrLf & ex.StackTrace & vbCrLf & vbCrLf & rep.ToString(), "Stół warsztatowy")
		Return
	Finally
		oApp.SilentOperation = silent
	End Try
	MessageBox.Show("Złożenie gotowe: " & Path.Combine(folder, "Stol_warsztatowy.iam") & vbCrLf & _
		"Liczba wiązań: " & nConstr & vbCrLf & vbCrLf & rep.ToString(), "Stół warsztatowy")
End Sub

' ==============================================================================
'  BUDOWA CAŁOŚCI
' ==============================================================================
Sub BuildAll()
	' ----- wymiary wynikowe -----
	Dim RX As Double = BLAT_X - 2 * NAD_X          ' 1440 – zewnętrzny wymiar ramy w X
	Dim RY As Double = BLAT_Y - NAD_Y              ' 690  – zewnętrzny wymiar ramy w Y
	Dim zRamaTop As Double = H_STOL - T_BLAT       ' 860
	Dim zRamaBot As Double = zRamaTop - P_RAMA     ' 810
	Dim L_noga As Double = zRamaBot - T_STOPKA     ' 804
	Dim L_ramaPop As Double = RY - 2 * P_RAMA      ' 590
	Dim L_rozB As Double = RY - 2 * P_RAMA         ' 590
	Dim L_rozT As Double = RX - 2 * P_RAMA         ' 1340
	Dim e As Double = (P_RAMA - S_ROZ) / 2         ' 5 – osiowanie rury 40 na rurze 50
	Dim kx0 As Double = RX - P_RAMA - 5 - KONT_X   ' 905
	Dim ky0 As Double = P_RAMA + 5                 ' 55
	Dim kz0 As Double = zRamaTop - KONT_H          ' 300
	Dim polka1 As Double = 490, polka2 As Double = 680   ' górne powierzchnie półek

	rep.AppendLine("Części:")
	' ----- części własne -----
	Dim fBlat As String = MakeBlat()
	Dim fStopka As String = MakeStopka()
	Dim fZasl As String = MakeZaslepka()
	Dim fKont As String = MakeKontener(polka1 - T_BLACHA - kz0, polka2 - T_BLACHA - kz0)
	Dim fPolka As String = MakePolka()
	Dim fFart As String = MakeFartuch()
	' ----- kształtowniki Content Center -----
	Dim fNoga As String = ProfilePart("Noga_RK50x50x3", P_RAMA, T_RURA, L_noga, "Noga stołu")
	Dim fRamaD As String = ProfilePart("Rama_podluzna_RK50x50x3", P_RAMA, T_RURA, RX, "Rama blatu – podłużnica")
	Dim fRamaK As String = ProfilePart("Rama_poprzeczna_RK50x50x3", P_RAMA, T_RURA, L_ramaPop, "Rama blatu – poprzeczka")
	Dim fRozB As String = ProfilePart("Rozporka_boczna_RK40x40x3", S_ROZ, T_RURA, L_rozB, "Rozpórka boczna")
	Dim fRozT As String = ProfilePart("Rozporka_tylna_RK40x40x3", S_ROZ, T_RURA, L_rozT, "Rozpórka tylna")
	Dim fSlup As String = ProfilePart("Slupek_fartucha_RK40x40x3", S_ROZ, T_RURA, SLUP_L, "Słupek fartucha")

	' ----- złożenie -----
	Dim asmDoc As AssemblyDocument = oApp.Documents.Add(DocumentTypeEnum.kAssemblyDocumentObject, _
		oApp.FileManager.GetTemplateFile(DocumentTypeEnum.kAssemblyDocumentObject, SystemOfMeasureEnum.kMetricSystemOfMeasure), True)
	asmDef = asmDoc.ComponentDefinition
	SetProps(asmDoc, "STOL-000", "Stół warsztatowy 1500x750x900 z fartuchem i kontenerem")

	' Stopki i nogi -------------------------------------------------------------
	Dim nx() As Double = {0, RX - P_RAMA}
	Dim ny() As Double = {0, RY - P_RAMA}
	Dim nm(,) As String = {{"LP", "LT"}, {"PP", "PT"}}   ' L/P = lewa/prawa, P/T = przód/tył
	Dim leg(1, 1) As ComponentOccurrence
	For i As Integer = 0 To 1
		For j As Integer = 0 To 1
			Dim cx As Double = nx(i) + P_RAMA / 2, cy As Double = ny(j) + P_RAMA / 2
			Dim st As ComponentOccurrence = PlaceAt(fStopka, "Stopka_" & nm(i, j), Nothing, -1, cx - A_STOPKA / 2, cy - A_STOPKA / 2, 0)
			ToPlane(st, 2, -1, 0)
			ToPlane(st, 0, -1, cx - A_STOPKA / 2)
			ToPlane(st, 1, -1, cy - A_STOPKA / 2)
			Dim lg As ComponentOccurrence = PlaceAt(fNoga, "Noga_" & nm(i, j), Nothing, 2, nx(i), ny(j), T_STOPKA)
			FaceToFace(lg, 2, -1, st, +1)                                     ' noga na stopce
			If i = 0 Then ToPlane(lg, 0, -1, 0) Else ToPlane(lg, 0, +1, RX)
			If j = 0 Then ToPlane(lg, 1, -1, 0) Else ToPlane(lg, 1, +1, RY)
			leg(i, j) = lg
		Next
	Next
	Dim nLP = leg(0, 0), nLT = leg(0, 1), nPP = leg(1, 0), nPT = leg(1, 1)

	' Rama blatu ----------------------------------------------------------------
	Dim rP As ComponentOccurrence = PlaceAt(fRamaD, "Rama_przod", Nothing, 0, 0, 0, zRamaBot)
	FaceToFace(rP, 2, -1, nLP, +1) : FaceToFace(rP, 0, -1, nLP, -1) : FaceToFace(rP, 1, -1, nLP, -1)
	Dim rT As ComponentOccurrence = PlaceAt(fRamaD, "Rama_tyl", Nothing, 0, 0, RY - P_RAMA, zRamaBot)
	FaceToFace(rT, 2, -1, nLT, +1) : FaceToFace(rT, 0, -1, nLT, -1) : FaceToFace(rT, 1, +1, nLT, +1)
	Dim rL As ComponentOccurrence = PlaceAt(fRamaK, "Rama_lewa", Nothing, 1, 0, P_RAMA, zRamaBot)
	FaceToFace(rL, 2, -1, nLP, +1) : FaceToFace(rL, 0, -1, nLP, -1) : FaceToFace(rL, 1, -1, rP, +1)
	Dim rR As ComponentOccurrence = PlaceAt(fRamaK, "Rama_prawa", Nothing, 1, RX - P_RAMA, P_RAMA, zRamaBot)
	FaceToFace(rR, 2, -1, nPP, +1) : FaceToFace(rR, 0, +1, nPP, +1) : FaceToFace(rR, 1, -1, rP, +1)
	Dim xs As Double = Math.Round((RX - P_RAMA) / 2)
	Dim rS As ComponentOccurrence = PlaceAt(fRamaK, "Rama_srodek", Nothing, 1, xs, P_RAMA, zRamaBot)
	FaceToFace(rS, 2, -1, rP, -1) : FaceToFace(rS, 1, -1, rP, +1) : ToPlane(rS, 0, -1, xs)

	' Rozpórki ------------------------------------------------------------------
	Dim zL As ComponentOccurrence = PlaceAt(fRozB, "Rozporka_lewa", Nothing, 1, e, P_RAMA, Z_ROZ)
	FaceToFace(zL, 1, -1, nLP, +1) : ToPlane(zL, 0, -1, e) : ToPlane(zL, 2, -1, Z_ROZ)
	Dim zR As ComponentOccurrence = PlaceAt(fRozB, "Rozporka_prawa", Nothing, 1, RX - P_RAMA + e, P_RAMA, Z_ROZ)
	FaceToFace(zR, 1, -1, nPP, +1) : ToPlane(zR, 0, -1, RX - P_RAMA + e) : FaceToFace(zR, 2, -1, zL, -1)
	Dim zT As ComponentOccurrence = PlaceAt(fRozT, "Rozporka_tylna", Nothing, 0, P_RAMA, RY - P_RAMA + e, Z_ROZ)
	FaceToFace(zT, 0, -1, nLT, +1) : ToPlane(zT, 1, -1, RY - P_RAMA + e) : FaceToFace(zT, 2, -1, zL, -1)

	' Blat ----------------------------------------------------------------------
	Dim bl As ComponentOccurrence = PlaceAt(fBlat, "Blat", Nothing, -1, -NAD_X, -NAD_Y, zRamaTop)
	FaceToFace(bl, 2, -1, rP, +1) : FaceToFace(bl, 1, +1, rT, +1) : ToPlane(bl, 0, -1, -NAD_X)

	' Słupki, zaślepki i fartuch ------------------------------------------------
	Dim sx() As Double = {e, RX - P_RAMA + e}
	Dim sNm() As String = {"lewy", "prawy"}
	Dim slupki(1) As ComponentOccurrence
	For i As Integer = 0 To 1
		Dim sl As ComponentOccurrence = PlaceAt(fSlup, "Slupek_" & sNm(i), Nothing, 2, sx(i), RY, SLUP_Z)
		FaceToFace(sl, 1, -1, If(i = 0, nLT, nPT), +1)      ' słupek przykręcony do tyłu nogi
		ToPlane(sl, 0, -1, sx(i)) : ToPlane(sl, 2, -1, SLUP_Z)
		slupki(i) = sl
		Dim zs As ComponentOccurrence = PlaceAt(fZasl, "Zaslepka_" & sNm(i), Nothing, -1, sx(i), RY, SLUP_Z + SLUP_L - 10)
		ToPlane(zs, 2, +1, SLUP_Z + SLUP_L + 3) : FaceToFace(zs, 0, -1, sl, -1) : FaceToFace(zs, 1, -1, sl, -1)
	Next
	Dim fa As ComponentOccurrence = PlaceAt(fFart, "Fartuch", New String() {"+X", "+Z", "-Y"}, -1, -NAD_X, RY - 22, FART_Z)
	FaceToFace(fa, 1, +1, slupki(0), -1) : ToPlane(fa, 0, -1, -NAD_X) : ToPlane(fa, 2, -1, FART_Z)

	' Kontener z półkami --------------------------------------------------------
	Dim ko As ComponentOccurrence = PlaceAt(fKont, "Kontener", Nothing, -1, kx0, ky0, kz0)
	FaceToFace(ko, 2, +1, bl, -1) : ToPlane(ko, 0, +1, kx0 + KONT_X) : ToPlane(ko, 1, -1, ky0)
	Dim pTop() As Double = {polka1, polka2}
	For i As Integer = 0 To 1
		Dim po As ComponentOccurrence = PlaceAt(fPolka, "Polka_" & (i + 1), Nothing, -1, kx0 + 2, ky0 + 5, pTop(i) - 20)
		ToPlane(po, 2, +1, pTop(i)) : ToPlane(po, 0, -1, kx0 + 2) : ToPlane(po, 1, -1, ky0 + 5)
	Next

	asmDoc.Update()
	Try
		Dim cam As Camera = oApp.ActiveView.Camera
		cam.ViewOrientationType = ViewOrientationTypeEnum.kIsoTopRightViewOrientation
		cam.Fit() : cam.Apply()
	Catch
	End Try
	Dim fAsm As String = Path.Combine(folder, "Stol_warsztatowy.iam")
	DeleteIfExists(fAsm)
	asmDoc.SaveAs(fAsm, False)
End Sub

' ==============================================================================
'  CZĘŚCI WŁASNE
' ==============================================================================
Function NewPart() As PartDocument
	Return oApp.Documents.Add(DocumentTypeEnum.kPartDocumentObject, _
		oApp.FileManager.GetTemplateFile(DocumentTypeEnum.kPartDocumentObject, SystemOfMeasureEnum.kMetricSystemOfMeasure), False)
End Function

Function SavePart(doc As PartDocument, name As String) As String
	Dim f As String = Path.Combine(folder, name & ".ipt")
	DeleteIfExists(f)
	doc.Update()
	doc.SaveAs(f, False)
	doc.Close(True)
	rep.AppendLine("  " & name & ".ipt")
	Return f
End Function

' Blat 1500x750x40 – sklejka; zaokrąglone narożniki R10 i fazka górnej krawędzi 2 mm
Function MakeBlat() As String
	Dim doc As PartDocument = NewPart()
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, 0, 0, BLAT_X, BLAT_Y, 0)
	Extrude(d, sk, T_BLAT, PartFeatureOperationEnum.kJoinOperation).Name = "Plyta_blatu"
	Try
		d.Features.FilletFeatures.AddSimple(VerticalEdges(d), 1.0).Name = "Narozniki_R10"
	Catch
	End Try
	Try
		Dim ec As EdgeCollection = oApp.TransientObjects.CreateEdgeCollection
		For Each ed As Edge In FindFace(d.SurfaceBodies, 2, +1, Nothing).Edges : ec.Add(ed) : Next
		d.Features.ChamferFeatures.AddUsingDistance(ec, 0.2).Name = "Fazka_2mm"
	Catch
	End Try
	SetMaterial(doc, {"Beech", "Buk", "Wood (Beech)", "Drewno (buk)", "Oak", "Dąb", "Wood", "Drewno"})
	SetProps(doc, "STOL-001", "Blat roboczy 1500x750x40, sklejka bukowa")
	Return SavePart(doc, "Blat")
End Function

' Stopka nogi 80x80x6 z otworem Ø13 pod stopkę poziomującą M12
Function MakeStopka() As String
	Dim doc As PartDocument = NewPart()
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, 0, 0, A_STOPKA, A_STOPKA, 0)
	Extrude(d, sk, T_STOPKA, PartFeatureOperationEnum.kJoinOperation).Name = "Plyta"
	Try
		d.Features.FilletFeatures.AddSimple(VerticalEdges(d), 0.8).Name = "Naroza_R8"
	Catch
	End Try
	Dim sk2 As PlanarSketch = SketchAtZ(d, 0)
	AddCircle(sk2, A_STOPKA / 2, A_STOPKA / 2, 6.5, 0)
	ExtrudeThrough(d, sk2, PartFeatureOperationEnum.kCutOperation).Name = "Otwor_M12"
	SetMaterial(doc, {"Steel", "Stal", "Steel, Mild", "Stal, miękka"})
	SetProps(doc, "STOL-002", "Stopka nogi 80x80x6 (zakończenie nogi)")
	Return SavePart(doc, "Stopka")
End Function

' Zaślepka 40x40 z tworzywa – zakończenie słupka (kołnierz 3 mm + czop 33x33x10)
Function MakeZaslepka() As String
	Dim doc As PartDocument = NewPart()
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, 0, 0, S_ROZ, S_ROZ, 0)
	Extrude(d, sk, 3, PartFeatureOperationEnum.kJoinOperation).Name = "Kolnierz"
	Dim sk2 As PlanarSketch = SketchAtZ(d, 0)
	Dim g As Double = (S_ROZ - 33) / 2
	AddRect(sk2, g, g, S_ROZ - g, S_ROZ - g, 0)
	Extrude(d, sk2, -10, PartFeatureOperationEnum.kJoinOperation).Name = "Czop"
	SetMaterial(doc, {"ABS Plastic", "Tworzywo ABS", "ABS", "Plastic", "Tworzywo sztuczne"})
	SetProps(doc, "STOL-003", "Zaślepka rury 40x40 (tworzywo)")
	Return SavePart(doc, "Zaslepka_40x40")
End Function

' Kontener 480x580x560 z blachy 1,5 – skorupa (Shell) z otwartym przodem
' + listwy oporowe pod dwie półki na wysokościach zR1, zR2 (górna pow. listwy, układ części)
Function MakeKontener(zR1 As Double, zR2 As Double) As String
	Dim doc As PartDocument = NewPart()
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, 0, 0, KONT_X, KONT_Y, 0)
	Extrude(d, sk, KONT_H, PartFeatureOperationEnum.kJoinOperation).Name = "Bryla"
	Dim fc As FaceCollection = oApp.TransientObjects.CreateFaceCollection
	fc.Add(FindFace(d.SurfaceBodies, 1, -1, Nothing))    ' ściana przednia – usunięta
	Dim sd As ShellDefinition = d.Features.ShellFeatures.CreateShellDefinition(fc, T_BLACHA / 10)
	sd.Direction = ShellDirectionEnum.kInsideShellDirection
	d.Features.ShellFeatures.Add(sd).Name = "Skorupa_1_5mm"
	For Each zr As Double In New Double() {zR1, zR2}
		Dim s As PlanarSketch = SketchAtZ(d, zr - 3)
		AddRect(s, T_BLACHA, 0, T_BLACHA + 10, KONT_Y - 5, zr - 3)
		AddRect(s, KONT_X - T_BLACHA - 10, 0, KONT_X - T_BLACHA, KONT_Y - 5, zr - 3)
		Extrude(d, s, 3, PartFeatureOperationEnum.kJoinOperation).Name = "Listwy_polki_Z" & CInt(zr)
	Next
	SetMaterial(doc, {"Steel", "Stal", "Steel, Mild", "Stal, miękka"})
	SetProps(doc, "STOL-004", "Kontener podblatowy 480x580x560, blacha 1,5")
	Return SavePart(doc, "Kontener")
End Function

' Półka kontenera 476x570 z blachy 1,5 z odgiętym rantem 20 mm
Function MakePolka() As String
	Dim doc As PartDocument = NewPart()
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	Dim w As Double = KONT_X - 2 * T_BLACHA - 1, g As Double = 570
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, 0, 0, w, g, 0)
	Extrude(d, sk, T_BLACHA, PartFeatureOperationEnum.kJoinOperation).Name = "Plyta_polki"
	Dim sk2 As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk2, 0, 0, w, T_BLACHA, 0)
	Extrude(d, sk2, -(20 - T_BLACHA), PartFeatureOperationEnum.kJoinOperation).Name = "Rant"
	SetMaterial(doc, {"Steel", "Stal", "Steel, Mild", "Stal, miękka"})
	SetProps(doc, "STOL-005", "Półka kontenera, blacha 1,5")
	Return SavePart(doc, "Polka_kontenera")
End Function

' Fartuch 1500x700 z blachy 2 mm, perforacja 10x10 co 38 mm (system półeczek
' i haczyków na narzędzia), ranty usztywniające 20 mm, 4 otwory montażowe Ø9.
' Układ części: płyta w XY, grubość w +Z (w złożeniu obrócona do pionu).
Function MakeFartuch() As String
	Dim doc As PartDocument = NewPart()
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, 0, 0, BLAT_X, FART_H, 0)
	Extrude(d, sk, 2, PartFeatureOperationEnum.kJoinOperation).Name = "Plyta"
	Dim sk2 As PlanarSketch = SketchAtZ(d, 2)
	AddRect(sk2, 0, 0, BLAT_X, FART_H, 2)
	AddRect(sk2, 2, 2, BLAT_X - 2, FART_H - 2, 2)
	Extrude(d, sk2, 20, PartFeatureOperationEnum.kJoinOperation).Name = "Ranty_20"
	' pojedynczy otwór kwadratowy 10x10
	Dim nX As Integer = 37, nY As Integer = 16, pitch As Double = 38
	Dim x0 As Double = (BLAT_X - (nX - 1) * pitch) / 2, y0 As Double = (FART_H - (nY - 1) * pitch) / 2
	Dim sk3 As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk3, x0 - 5, y0 - 5, x0 + 5, y0 + 5, 0)
	Dim hole As ExtrudeFeature = ExtrudeThrough(d, sk3, PartFeatureOperationEnum.kCutOperation)
	hole.Name = "Perforacja_10x10"
	' wzór prostokątny
	Dim oc As ObjectCollection = oApp.TransientObjects.CreateObjectCollection
	oc.Add(hole)
	Try
		Dim pd As RectangularPatternFeatureDefinition = d.Features.RectangularPatternFeatures.CreateDefinition(oc, d.WorkAxes.Item(1), True, nX, pitch / 10)
		pd.YDirectionEntity = d.WorkAxes.Item(2)
		pd.NaturalYDirection = True
		pd.YCount = nY
		pd.YSpacing = pitch / 10
		d.Features.RectangularPatternFeatures.Add(pd).Name = "Wzor_perforacji"
	Catch
		d.Features.RectangularPatternFeatures.Add(oc, d.WorkAxes.Item(1), True, nX, pitch / 10, , , _
			d.WorkAxes.Item(2), True, nY, pitch / 10).Name = "Wzor_perforacji"
	End Try
	' otwory montażowe do słupków
	Dim sk4 As PlanarSketch = SketchAtZ(d, 0)
	Dim e As Double = (P_RAMA - S_ROZ) / 2
	For Each xm As Double In New Double() {NAD_X + e + S_ROZ / 2, BLAT_X - NAD_X - P_RAMA + e + S_ROZ / 2}
		For Each ym As Double In New Double() {30, FART_H - 30}
			AddCircle(sk4, xm, ym, 4.5, 0)
		Next
	Next
	ExtrudeThrough(d, sk4, PartFeatureOperationEnum.kCutOperation).Name = "Otwory_montazowe"
	SetMaterial(doc, {"Steel", "Stal", "Steel, Mild", "Stal, miękka"})
	SetProps(doc, "STOL-006", "Fartuch perforowany 1500x700, blacha 2 mm")
	Return SavePart(doc, "Fartuch")
End Function

' ==============================================================================
'  KSZTAŁTOWNIKI – CONTENT CENTER (z rezerwowym profilem parametrycznym)
' ==============================================================================
Function ProfilePart(name As String, a As Double, t As Double, L As Double, desc As String) As String
	Dim f As String = Path.Combine(folder, name & "_L" & CInt(L) & ".ipt")
	DeleteIfExists(f)
	Dim cc As String = Nothing
	Try
		cc = ContentCenterMember(a, t, L, f)
	Catch ex As Exception
		rep.AppendLine("  [CC] " & ex.Message)
	End Try
	If cc IsNot Nothing Then
		Try
			Dim doc As PartDocument = oApp.Documents.Open(cc, False)
			SetProps(doc, Nothing, desc & " – rura kwadratowa " & a & "x" & a & "x" & t & ", L=" & L)
			doc.Save2(True)
			doc.Close(True)
		Catch
		End Try
		rep.AppendLine("  " & Path.GetFileName(cc) & "  (Content Center)")
		Return cc
	End If
	' --- profil rezerwowy ---
	Dim pd As PartDocument = NewPart()
	Dim d As PartComponentDefinition = pd.ComponentDefinition
	d.Parameters.UserParameters.AddByExpression("Dlugosc_L", CInt(L).ToString(inv) & " mm", UnitsTypeEnum.kMillimeterLengthUnits)
	Dim sk As PlanarSketch = SketchAtZ(d, 0)
	AddRect(sk, -a / 2, -a / 2, a / 2, a / 2, 0)
	AddRect(sk, -a / 2 + t, -a / 2 + t, a / 2 - t, a / 2 - t, 0)
	Dim prof As Profile = sk.Profiles.AddForSolid
	Dim ed As ExtrudeDefinition = d.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kJoinOperation)
	ed.SetDistanceExtent("Dlugosc_L", PartFeatureExtentDirectionEnum.kPositiveExtentDirection)
	d.Features.ExtrudeFeatures.Add(ed).Name = "Profil_RK" & a & "x" & a & "x" & t
	SetMaterial(pd, {"Steel", "Stal", "Steel, Mild", "Stal, miękka"})
	SetProps(pd, Nothing, desc & " – rura kwadratowa " & a & "x" & a & "x" & t & ", L=" & L)
	rep.AppendLine("  " & name & " – brak CC, utworzono profil parametryczny")
	Return SavePart(pd, Path.GetFileNameWithoutExtension(f))
End Function

Function ContentCenterMember(a As Double, t As Double, L As Double, customFile As String) As String
	If ccFamilies Is Nothing Then
		ccFamilies = New List(Of ContentFamily)
		Dim top As ContentTreeViewNode = oApp.ContentCenter.TreeViewTopNode
		Dim start As New List(Of ContentTreeViewNode)
		For Each ch As ContentTreeViewNode In top.ChildNodes
			Dim n As String = ch.DisplayName.ToLower()
			If n.Contains("structural") OrElse n.Contains("kształt") OrElse n.Contains("ksztalt") OrElse n.Contains("profil") Then start.Add(ch)
		Next
		If start.Count = 0 Then start.Add(top)
		For Each s As ContentTreeViewNode In start : CollectFamilies(s) : Next
	End If
	' kolejność preferencji: EN 10219-2 kwadrat, EN 10210-2 kwadrat, dowolna rura kwadratowa
	Dim prefs()() As String = {New String() {"10219"}, New String() {"10210"}, New String() {""}}
	For Each p() As String In prefs
		For Each fam As ContentFamily In ccFamilies
			Dim n As String = fam.DisplayName.ToLower()
			If Not n.Contains(p(0)) Then Continue For
			If Not (n.Contains("square") OrElse n.Contains("kwadr") OrElse n.Contains("shs")) Then Continue For
			Dim row As ContentTableRow = FindRow(fam, a, a, t)
			If row Is Nothing Then Continue For
			Dim lenKey As String = Nothing
			For Each col As ContentTableColumn In fam.TableColumns
				Dim iname As String = col.InternalName.ToUpper()
				Dim head As String = col.DisplayHeading.ToLower()
				If iname = "B_L" OrElse iname = "G_L" OrElse head.Contains("length") OrElse head.Contains("dług") OrElse head.Contains("dlug") Then
					lenKey = col.InternalName : Exit For
				End If
			Next
			Dim nv As NameValueMap = oApp.TransientObjects.CreateNameValueMap
			If lenKey IsNot Nothing Then nv.Add(lenKey, L)
			Dim reason As MemberManagerErrorsEnum
			Dim msg As String = ""
			Dim res As String = fam.CreateMember(row, reason, msg, ContentMemberRefreshEnum.kRefreshOutOfDateParts, True, customFile, nv)
			If String.IsNullOrEmpty(res) OrElse Not File.Exists(res) Then
				rep.AppendLine("  [CC] " & fam.DisplayName & ": " & msg)
				Continue For
			End If
			If FixLength(res, L) Then Return res
		Next
	Next
	Return Nothing
End Function

Sub CollectFamilies(node As ContentTreeViewNode)
	For Each fam As ContentFamily In node.Families : ccFamilies.Add(fam) : Next
	For Each ch As ContentTreeViewNode In node.ChildNodes : CollectFamilies(ch) : Next
End Sub

' wiersz tabeli rodziny, którego rozmiar to a x b x t (np. "50 x 50 x 3", "50x50x3,0")
Function FindRow(fam As ContentFamily, a As Double, b As Double, t As Double) As ContentTableRow
	Dim nCol As Integer = fam.TableColumns.Count
	For Each row As ContentTableRow In fam.TableRows
		For i As Integer = 1 To nCol
			Dim v As String = ""
			Try : v = CStr(row.Item(i).Value) : Catch : Continue For : End Try
			v = v.ToLower().Replace(" ", "").Replace("×", "x").Replace("*", "x").Replace(",", ".")
			Dim parts() As String = v.Split("x"c)
			If parts.Length <> 3 Then Continue For
			Dim n(2) As Double, ok As Boolean = True
			For k As Integer = 0 To 2
				If Not Double.TryParse(parts(k), NumberStyles.Float, inv, n(k)) Then ok = False
			Next
			If ok AndAlso Math.Abs(n(0) - a) < 0.01 AndAlso Math.Abs(n(1) - b) < 0.01 AndAlso Math.Abs(n(2) - t) < 0.01 Then Return row
		Next
	Next
	Return Nothing
End Function

' sprawdza długość wygenerowanego elementu; w razie potrzeby ustawia parametr długości
Function FixLength(file As String, L As Double) As Boolean
	Dim doc As PartDocument = oApp.Documents.Open(file, False)
	Dim d As PartComponentDefinition = doc.ComponentDefinition
	If Math.Abs(LongestMm(d) - L) > 0.5 Then
		For Each pn As String In New String() {"B_L", "G_L", "L"}
			Try
				d.Parameters.Item(pn).Expression = CInt(L).ToString(inv) & " mm"
				doc.Update()
				If Math.Abs(LongestMm(d) - L) <= 0.5 Then Exit For
			Catch
			End Try
		Next
	End If
	Dim ok As Boolean = Math.Abs(LongestMm(d) - L) <= 0.5
	If ok Then doc.Save2(True)
	doc.Close(True)
	Return ok
End Function

Function LongestMm(d As PartComponentDefinition) As Double
	Dim rb As Box = d.RangeBox
	Return 10 * Math.Max(rb.MaxPoint.X - rb.MinPoint.X, Math.Max(rb.MaxPoint.Y - rb.MinPoint.Y, rb.MaxPoint.Z - rb.MinPoint.Z))
End Function

' ==============================================================================
'  NARZĘDZIA: SZKICE / OPERACJE (API pracuje w cm)
' ==============================================================================
Function SketchAtZ(d As PartComponentDefinition, zMm As Double) As PlanarSketch
	Dim pl As WorkPlane = d.WorkPlanes.Item(3)        ' XY
	If Math.Abs(zMm) > 0.0001 Then
		pl = d.WorkPlanes.AddByPlaneAndOffset(d.WorkPlanes.Item(3), zMm / 10)
		pl.Visible = False
	End If
	Return d.Sketches.Add(pl)
End Function

Function P2(sk As PlanarSketch, xMm As Double, yMm As Double, zMm As Double) As Point2d
	Return sk.ModelToSketchSpace(oTG.CreatePoint(xMm / 10, yMm / 10, zMm / 10))
End Function

Sub AddRect(sk As PlanarSketch, x0 As Double, y0 As Double, x1 As Double, y1 As Double, z As Double)
	sk.SketchLines.AddAsTwoPointRectangle(P2(sk, x0, y0, z), P2(sk, x1, y1, z))
End Sub

Sub AddCircle(sk As PlanarSketch, cx As Double, cy As Double, rMm As Double, z As Double)
	sk.SketchCircles.AddByCenterRadius(P2(sk, cx, cy, z), rMm / 10)
End Sub

Function Extrude(d As PartComponentDefinition, sk As PlanarSketch, hMm As Double, op As PartFeatureOperationEnum) As ExtrudeFeature
	Dim ed As ExtrudeDefinition = d.Features.ExtrudeFeatures.CreateExtrudeDefinition(sk.Profiles.AddForSolid, op)
	Dim dirn As PartFeatureExtentDirectionEnum = If(hMm >= 0, PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureExtentDirectionEnum.kNegativeExtentDirection)
	ed.SetDistanceExtent(Math.Abs(hMm) / 10, dirn)
	Return d.Features.ExtrudeFeatures.Add(ed)
End Function

Function ExtrudeThrough(d As PartComponentDefinition, sk As PlanarSketch, op As PartFeatureOperationEnum) As ExtrudeFeature
	Dim ed As ExtrudeDefinition = d.Features.ExtrudeFeatures.CreateExtrudeDefinition(sk.Profiles.AddForSolid, op)
	ed.SetThroughAllExtent(PartFeatureExtentDirectionEnum.kSymmetricExtentDirection)
	Return d.Features.ExtrudeFeatures.Add(ed)
End Function

Function VerticalEdges(d As PartComponentDefinition) As EdgeCollection
	Dim ec As EdgeCollection = oApp.TransientObjects.CreateEdgeCollection
	For Each ed As Edge In d.SurfaceBodies.Item(1).Edges
		If ed.GeometryType = CurveTypeEnum.kLineSegmentCurve OrElse ed.GeometryType = CurveTypeEnum.kLineCurve Then
			Dim p1 As Point = ed.StartVertex.Point, p2 As Point = ed.StopVertex.Point
			If Math.Abs(p1.X - p2.X) < 0.0001 AndAlso Math.Abs(p1.Y - p2.Y) < 0.0001 Then ec.Add(ed)
		End If
	Next
	Return ec
End Function

' Ściana płaska o normalnej zewnętrznej (side)*oś, leżąca najdalej w tym kierunku.
' axis: 0=X 1=Y 2=Z; m – macierz położenia wystąpienia (Nothing = układ części)
Function FindFace(bodies As SurfaceBodies, axis As Integer, side As Integer, m As Matrix) As Face
	Dim best As Face = Nothing, bestV As Double = 0
	For Each b As SurfaceBody In bodies
		For Each f As Face In b.Faces
			If f.SurfaceType <> SurfaceTypeEnum.kPlaneSurface Then Continue For
			Dim p As Point = f.PointOnFace
			Dim pts() As Double = {p.X, p.Y, p.Z}
			Dim nrm(2) As Double
			f.Evaluator.GetNormalAtPoint(pts, nrm)
			Dim v As Vector = oTG.CreateVector(nrm(0), nrm(1), nrm(2))
			Dim pp As Point = p.Copy()
			If m IsNot Nothing Then v.TransformBy(m) : pp.TransformBy(m)
			Dim nv() As Double = {v.X, v.Y, v.Z}
			Dim pv() As Double = {pp.X, pp.Y, pp.Z}
			If nv(axis) * side < 0.999 Then Continue For
			If best Is Nothing OrElse pv(axis) * side > bestV * side + 0.00001 Then
				best = f : bestV = pv(axis)
			End If
		Next
	Next
	If best Is Nothing Then Throw New Exception("Nie znaleziono ściany (oś " & axis & ", strona " & side & ")")
	Return best
End Function

Sub SetMaterial(doc As PartDocument, names() As String)
	Try
		For Each nm As String In names
			For Each lib As AssetLibrary In oApp.AssetLibraries
				For Each a As Asset In lib.MaterialAssets
					If String.Compare(a.DisplayName, nm, True) = 0 Then
						Dim loc As MaterialAsset = Nothing
						Try : loc = doc.MaterialAssets.Item(a.DisplayName) : Catch : End Try
						If loc Is Nothing Then loc = a.CopyTo(doc)
						doc.ActiveMaterial = loc
						Return
					End If
				Next
			Next
		Next
	Catch
	End Try
End Sub

Sub SetProps(doc As Document, pn As String, desc As String)
	Try
		Dim ps As PropertySet = doc.PropertySets.Item("Design Tracking Properties")
		If pn IsNot Nothing Then ps.Item("Part Number").Value = pn
		ps.Item("Description").Value = desc
	Catch
	End Try
End Sub

Sub DeleteIfExists(f As String)
	For Each d As Document In oApp.Documents
		If String.Compare(d.FullFileName, f, True) = 0 Then
			Throw New Exception("Plik " & f & " jest otwarty w Inventorze – zamknij go i uruchom regułę ponownie.")
		End If
	Next
	If File.Exists(f) Then File.Delete(f)
End Sub

' ==============================================================================
'  NARZĘDZIA: ZŁOŻENIE I WIĄZANIA
' ==============================================================================
Function AxisVec(code As String) As Double()
	Dim s As Double = If(code(0) = "-"c, -1, 1)
	Dim v(2) As Double
	v("XYZ".IndexOf(code(1))) = s
	Return v
End Function

' Wstawia część tak, by jej obwiednia zaczynała się w (x0,y0,z0) [mm].
' rot – obrazy osi X,Y,Z części w złożeniu, np. {"+X","+Z","-Y"};
' rot = Nothing i longAxis>=0 – kształtownik: najdłuższa oś części obracana na longAxis.
Function PlaceAt(file As String, occName As String, rot() As String, longAxis As Integer, x0 As Double, y0 As Double, z0 As Double) As ComponentOccurrence
	Dim m As Matrix = oTG.CreateMatrix
	Dim occ As ComponentOccurrence = asmDef.Occurrences.Add(file, m)
	Dim rb As Box = occ.Definition.RangeBox
	Dim mn() As Double = {rb.MinPoint.X, rb.MinPoint.Y, rb.MinPoint.Z}
	Dim mx() As Double = {rb.MaxPoint.X, rb.MaxPoint.Y, rb.MaxPoint.Z}
	If rot Is Nothing Then
		If longAxis < 0 Then
			rot = New String() {"+X", "+Y", "+Z"}
		Else
			Dim la As Integer = 0
			For k As Integer = 1 To 2
				If mx(k) - mn(k) > mx(la) - mn(la) Then la = k
			Next
			Dim s As Integer = (longAxis - la + 3) Mod 3      ' permutacja cykliczna (det = +1)
			rot = New String(2) {}
			For k As Integer = 0 To 2 : rot(k) = "+" & "XYZ"((k + s) Mod 3) : Next
		End If
	End If
	Dim ex() As Double = AxisVec(rot(0)), ey() As Double = AxisVec(rot(1)), ez() As Double = AxisVec(rot(2))
	Dim rmin() As Double = {1.0E+30, 1.0E+30, 1.0E+30}
	For Each cx As Double In New Double() {mn(0), mx(0)}
		For Each cy As Double In New Double() {mn(1), mx(1)}
			For Each cz As Double In New Double() {mn(2), mx(2)}
				For a As Integer = 0 To 2
					rmin(a) = Math.Min(rmin(a), cx * ex(a) + cy * ey(a) + cz * ez(a))
				Next
			Next
		Next
	Next
	Dim tgt() As Double = {x0 / 10, y0 / 10, z0 / 10}
	m.SetCoordinateSystem(oTG.CreatePoint(tgt(0) - rmin(0), tgt(1) - rmin(1), tgt(2) - rmin(2)), _
		oTG.CreateVector(ex(0), ex(1), ex(2)), oTG.CreateVector(ey(0), ey(1), ey(2)), oTG.CreateVector(ez(0), ez(1), ez(2)))
	occ.Transformation = m
	Try : occ.Name = occName : Catch : End Try
	Return occ
End Function

Function OccFace(occ As ComponentOccurrence, axis As Integer, side As Integer) As Object
	Dim d As PartComponentDefinition = occ.Definition
	Dim f As Face = FindFace(d.SurfaceBodies, axis, side, occ.Transformation)
	Dim proxy As Object = Nothing
	occ.CreateGeometryProxy(f, proxy)
	Return proxy
End Function

' Płaszczyzna konstrukcyjna złożenia prostopadła do osi, w położeniu posMm
Function GetPlane(axis As Integer, posMm As Double) As WorkPlane
	Dim origin As WorkPlane = asmDef.WorkPlanes.Item(axis + 1)   ' 1=YZ 2=XZ 3=XY
	If Math.Abs(posMm) < 0.0001 Then Return origin
	Dim key As String = "XYZ"(axis) & "=" & posMm.ToString("0.#", inv)
	If planeCache.ContainsKey(key) Then Return planeCache(key)
	Dim wp As WorkPlane = asmDef.WorkPlanes.AddByPlaneAndOffset(origin, posMm / 10)
	Try : wp.Name = "PL_" & key.Replace("=", "_").Replace("-", "m").Replace(".", "_") : Catch : End Try
	wp.Visible = False
	planeCache(key) = wp
	Return wp
End Function

' Ściana wystąpienia (normalna side*oś) leżąca w płaszczyźnie oś = posMm.
' Normalna płaszczyzny konstrukcyjnej = +oś, więc side=+1 -> Wyrównanie, side=-1 -> Zestawienie.
Sub ToPlane(occ As ComponentOccurrence, axis As Integer, side As Integer, posMm As Double)
	Dim f As Object = OccFace(occ, axis, side)
	Dim wp As WorkPlane = GetPlane(axis, posMm)
	Dim c As AssemblyConstraint
	If side > 0 Then
		c = asmDef.Constraints.AddFlushConstraint(f, wp, 0)
	Else
		c = asmDef.Constraints.AddMateConstraint(f, wp, 0)
	End If
	NameConstraint(c, occ.Name & "-" & wp.Name)
End Sub

' Wiązanie ściana–ściana między dwiema częściami (normalne przeciwne -> Zestawienie, zgodne -> Wyrównanie)
Sub FaceToFace(a As ComponentOccurrence, axis As Integer, sideA As Integer, b As ComponentOccurrence, sideB As Integer)
	Dim fa As Object = OccFace(a, axis, sideA)
	Dim fb As Object = OccFace(b, axis, sideB)
	Dim c As AssemblyConstraint
	If sideA = sideB Then
		c = asmDef.Constraints.AddFlushConstraint(fa, fb, 0)
	Else
		c = asmDef.Constraints.AddMateConstraint(fa, fb, 0)
	End If
	NameConstraint(c, a.Name & "-" & b.Name)
End Sub

Sub NameConstraint(c As AssemblyConstraint, baseName As String)
	nConstr += 1
	Dim kind As String = If(TypeOf c Is FlushConstraint, "Wyrownanie", "Zestawienie")
	Try : c.Name = kind & "_" & nConstr.ToString("000") & "_" & baseName.Replace(":", "") : Catch : End Try
End Sub
