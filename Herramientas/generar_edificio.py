"""Genera edificios de prueba .glb (N pisos, escaleras, habitaciones, piso de color distinto por nivel)."""
import sys
import numpy as np
import trimesh
from trimesh.visual.material import PBRMaterial
from trimesh.visual import TextureVisuals

W, D = 12.0, 10.0          # planta (m)
H = 3.0                    # altura entre pisos
T = 0.20                   # espesor de losa
WALL = 0.15
RISE, RUN = 3.0 / 16, 0.28 # 16 contrahuellas
SZ0, SZ1 = 8.75, 9.85      # franja de la escalera (z)

COLORES_PISO = [(0.70, 0.78, 0.90), (0.92, 0.84, 0.66), (0.66, 0.86, 0.66),
                (0.92, 0.70, 0.76), (0.80, 0.72, 0.92), (0.95, 0.90, 0.60)]


def mat(nombre, rgb):
    return PBRMaterial(name=nombre, baseColorFactor=[*rgb, 1.0], metallicFactor=0.0, roughnessFactor=0.9)


M_MURO = mat("muro", (0.93, 0.93, 0.91))
M_ESCALERA = mat("escalera", (0.55, 0.55, 0.58))
M_TECHO = mat("techo", (0.60, 0.35, 0.30))
M_TERRENO = mat("terreno", (0.45, 0.60, 0.40))


def caja(escena, nombre, xmin, xmax, ymin, ymax, zmin, zmax, material):
    ext = [xmax - xmin, ymax - ymin, zmax - zmin]
    if min(ext) <= 0:
        return
    centro = [(xmin + xmax) / 2, (ymin + ymax) / 2, (zmin + zmax) / 2]
    m = trimesh.creation.box(extents=ext, transform=trimesh.transformations.translation_matrix(centro))
    m.visual = TextureVisuals(material=material)
    escena.add_geometry(m, geom_name=nombre, node_name=nombre)


def tramo(k):
    """Escalera que sube del piso k al k+1. Pares: +x desde x=1; impares: -x desde x=11."""
    return (1.0, +1) if k % 2 == 0 else (11.0, -1)


def hueco(k):
    """Hueco en la losa k+1 sobre el tramo k."""
    x0, d = tramo(k)
    x1 = x0 + d * 16 * RUN
    return (min(x0, x1) - 0.2, max(x0, x1) + 0.3)


def generar(pisos, salida):
    e = trimesh.Scene()
    caja(e, "terreno", -9, W + 9, -0.10, 0.0, -9, D + 9, M_TERRENO)

    for n in range(pisos + 1):           # losa n (la última es la cubierta)
        y = n * H
        es_cubierta = n == pisos
        m = M_TECHO if es_cubierta else mat(f"piso_{n + 1}", COLORES_PISO[n % len(COLORES_PISO)])
        nombre = "cubierta" if es_cubierta else f"losa_piso_{n + 1}"
        caja(e, nombre + "_a", 0, W, y, y + T, 0, SZ0 - 0.05, m)
        if n == 0 or es_cubierta:   # planta baja y cubierta: losa completa
            caja(e, nombre + "_b", 0, W, y, y + T, SZ0 - 0.05, D, m)
        else:                       # pisos superiores: hueco sobre la escalera que llega
            hx0, hx1 = hueco(n - 1)
            caja(e, nombre + "_b1", 0, hx0, y, y + T, SZ0 - 0.05, D, m)
            caja(e, nombre + "_b2", hx1, W, y, y + T, SZ0 - 0.05, D, m)

    for k in range(pisos):
        y0, y1 = k * H + T, (k + 1) * H
        p = f"p{k + 1}"
        # Muros exteriores (puerta en la fachada sur del primer piso)
        if k == 0:
            caja(e, f"muro_sur_a_{p}", 0, 5.0, y0, y1, 0, WALL, M_MURO)
            caja(e, f"muro_sur_b_{p}", 6.2, W, y0, y1, 0, WALL, M_MURO)
            caja(e, f"dintel_sur_{p}", 5.0, 6.2, y0 + 2.2, y1, 0, WALL, M_MURO)
        else:
            caja(e, f"muro_sur_{p}", 0, W, y0, y1, 0, WALL, M_MURO)
        caja(e, f"muro_norte_{p}", 0, W, y0, y1, D - WALL, D, M_MURO)
        caja(e, f"muro_oeste_{p}", 0, WALL, y0, y1, 0, D, M_MURO)
        caja(e, f"muro_este_{p}", W - WALL, W, y0, y1, 0, D, M_MURO)
        # Tabiques interiores con vano de puerta (distintos por piso para que el minimapa cambie)
        if k % 2 == 0:
            caja(e, f"tabique_a1_{p}", 6.0, 6.0 + WALL, y0, y1, 0, 2.0, M_MURO)
            caja(e, f"tabique_a2_{p}", 6.0, 6.0 + WALL, y0, y1, 3.0, 6.5, M_MURO)
            caja(e, f"tabique_b_{p}", 0, 3.5, y0, y1, 5.0, 5.0 + WALL, M_MURO)
        else:
            caja(e, f"tabique_a1_{p}", 4.0, 4.0 + WALL, y0, y1, 0, 4.0, M_MURO)
            caja(e, f"tabique_b1_{p}", 4.0, 8.0, y0, y1, 6.0, 6.0 + WALL, M_MURO)
            caja(e, f"tabique_b2_{p}", 9.0, W, y0, y1, 6.0, 6.0 + WALL, M_MURO)
        # Escalera hacia el piso siguiente
        if k < pisos - 1:
            x0, d = tramo(k)
            base = k * H + T
            for i in range(16):
                xa, xb = x0 + d * i * RUN, x0 + d * (i + 1) * RUN
                top = (k * H) + (i + 1) * RISE + T
                caja(e, f"escalon_{p}_{i:02d}", min(xa, xb), max(xa, xb), base, top, SZ0, SZ1, M_ESCALERA)

    e.export(salida)
    print("OK", salida, len(e.geometry), "piezas")


if __name__ == "__main__":
    generar(int(sys.argv[1]), sys.argv[2])
