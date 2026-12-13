"""Generuje podgląd stołu warsztatowego jako złożenie STEP (CadQuery).
Geometria i wymiary zgodne z regułą iLogic StolWarsztatowy_iLogic.vb.
Uruchomienie:  pip install cadquery  &&  python generuj_step.py
"""
import cadquery as cq

H, BX, BY, TB, NX, NY = 900, 1500, 750, 40, 30, 60
P, S, T, TS, AS = 50, 40, 3, 6, 80
RX, RY = BX - 2 * NX, BY - NY
ZT, ZB = H - TB, H - TB - P
E = (P - S) / 2
KX, KY, KH, TBL = 480, 580, 560, 1.5
kx0, ky0, kz0 = RX - P - 5 - KX, P + 5, ZT - KH

steel = cq.Color(0.35, 0.38, 0.42)
wood = cq.Color(0.80, 0.62, 0.40)
grey = cq.Color(0.6, 0.6, 0.62)
black = cq.Color(0.1, 0.1, 0.1)


def box(x0, y0, z0, dx, dy, dz):
    return cq.Workplane("XY").box(dx, dy, dz, centered=False).translate((x0, y0, z0))


def tube(a, L, axis, x0, y0, z0):
    w = cq.Workplane("XY").rect(a, a).rect(a - 2 * T, a - 2 * T).extrude(L)
    w = w.translate((a / 2, a / 2, 0))
    if axis == "X":
        w = w.rotate((0, 0, 0), (1, 1, 1), 120)  # Z->X
    elif axis == "Y":
        w = w.rotate((0, 0, 0), (1, 1, 1), 240)  # Z->Y
    bb = w.val().BoundingBox()
    return w.translate((x0 - bb.xmin, y0 - bb.ymin, z0 - bb.zmin))


asm = cq.Assembly(name="Stol_warsztatowy")
for i, x in enumerate([0, RX - P]):
    for j, y in enumerate([0, RY - P]):
        n = ["L", "P"][i] + ["P", "T"][j]
        st = (cq.Workplane("XY").rect(AS, AS).extrude(TS).edges("|Z").fillet(8)
              .faces(">Z").workplane().hole(13).translate((x + P / 2, y + P / 2, 0)))
        asm.add(st, name=f"Stopka_{n}", color=steel)
        asm.add(tube(P, ZB - TS, "Z", x, y, TS), name=f"Noga_{n}", color=steel)

asm.add(tube(P, RX, "X", 0, 0, ZB), name="Rama_przod", color=steel)
asm.add(tube(P, RX, "X", 0, RY - P, ZB), name="Rama_tyl", color=steel)
for nm, x in [("lewa", 0), ("prawa", RX - P), ("srodek", round((RX - P) / 2))]:
    asm.add(tube(P, RY - 2 * P, "Y", x, P, ZB), name=f"Rama_{nm}", color=steel)
asm.add(tube(S, RY - 2 * P, "Y", E, P, 150), name="Rozporka_lewa", color=steel)
asm.add(tube(S, RY - 2 * P, "Y", RX - P + E, P, 150), name="Rozporka_prawa", color=steel)
asm.add(tube(S, RX - 2 * P, "X", P, RY - P + E, 150), name="Rozporka_tylna", color=steel)

blat = (cq.Workplane("XY").rect(BX, BY, centered=False).extrude(TB)
        .edges("|Z").fillet(10).faces(">Z").edges().chamfer(2).translate((-NX, -NY, ZT)))
asm.add(blat, name="Blat", color=wood)

for nm, x in [("lewy", E), ("prawy", RX - P + E)]:
    asm.add(tube(S, 1200, "Z", x, RY, 450), name=f"Slupek_{nm}", color=steel)
    cap = box(x, RY, 1650, S, S, 3).union(box(x + 3.5, RY + 3.5, 1640, 33, 33, 10))
    asm.add(cap, name=f"Zaslepka_{nm}", color=black)

# fartuch: płyta w płaszczyźnie XZ, tył na y = RY
FH, FZ = 700, 920
f = box(-NX, RY - 2, FZ, BX, 2, FH)
f = f.union(box(-NX, RY - 22, FZ, BX, 20, FH).cut(box(-NX + 2, RY - 22, FZ + 2, BX - 4, 20, FH - 4)))
holes = None
x0, z0 = (BX - 36 * 38) / 2, (FH - 15 * 38) / 2
for c in range(37):
    for r in range(16):
        h = box(-NX + x0 - 5 + c * 38, RY - 5, FZ + z0 - 5 + r * 38, 10, 10, 10)
        holes = h if holes is None else holes.union(h)
f = f.cut(holes)
asm.add(f, name="Fartuch", color=grey)

k = box(kx0, ky0, kz0, KX, KY, KH).faces("<Y").shell(-TBL)
for pt in (490, 680):
    zr = pt - TBL - 3
    k = k.union(box(kx0 + TBL, ky0, zr, 10, KY - 5, 3)).union(box(kx0 + KX - TBL - 10, ky0, zr, 10, KY - 5, 3))
asm.add(k, name="Kontener", color=cq.Color(0.15, 0.35, 0.6))
for i, pt in enumerate((490, 680), 1):
    w = KX - 2 * TBL - 1
    p = box(kx0 + 2, ky0 + 5, pt - TBL, w, 570, TBL).union(box(kx0 + 2, ky0 + 5, pt - 20, w, TBL, 20))
    asm.add(p, name=f"Polka_{i}", color=cq.Color(0.2, 0.45, 0.7))

asm.save("Stol_warsztatowy_podglad.step")
print("zapisano Stol_warsztatowy_podglad.step")
