# Repositorio del equipo – Visor Arquitectura MR

Copia propia del [repositorio original](https://github.com/DahGhoul/VisorArquitecturaMR) para el avance de las 3 funcionalidades.

| Rama | Para qué |
|---|---|
| `main` | El original, **sin cambios**. Nadie trabaja aquí |
| `develop` | Original + base del equipo. Aquí se integra |
| `feature/personas-maqueta` | Grupo 1 |
| `feature/objetos-dinamicos` | Grupo 2 |
| `feature/minimapa-pisos` | Grupo 3 |

Qué trae la base (`develop`):

- `Assets/Scripts/VisorArquitectura/VisorArquitecturaManager.API.cs` – lectura del estado del visor.
- `Assets/Features/_Comun/` – `VisorEventos` (eventos) y `CargadorModeloPrueba` (teclas 1–9 en el Editor).
- `Assets/Features/PersonasMaqueta/`, `ObjetosDinamicos/`, `MinimapaPisos/` – contratos de cada grupo con `TODO`.
- `Assets/StreamingAssets/` – `casa_prueba_2pisos.glb` y `edificio_prueba_4pisos.glb`.
- `Docs/Equipo/` – instrucciones generales y de cada grupo.
- `Herramientas/generar_edificio.py` – genera más edificios de prueba (`python generar_edificio.py 3 edificio_3pisos.glb`, requiere `pip install trimesh`).

---

## A. Subirlo a GitHub (solo el coordinador general, una vez)

En **Git Bash** o **PowerShell**, dentro de `D:\Proyectos\Unity\VisorArquitecturaMR`:

1. Traer los archivos grandes (Git LFS) del original:
   ```
   git lfs install
   git lfs fetch --all upstream
   git lfs checkout
   git status
   ```
   `git status` debe decir que no hay cambios.
2. En GitHub: **New repository**, nombre por ejemplo `VisorArquitecturaMR-Equipo`, **vacío** (sin README, sin .gitignore, sin licencia).
3. Conectar y subir todo:
   ```
   git remote add origin https://github.com/Junior-Ray/VisorArquitecturaMR-Equipo.git
   git lfs push --all origin
   git push -u origin main develop feature/personas-maqueta feature/objetos-dinamicos feature/minimapa-pisos
   ```
4. En GitHub → **Settings**:
   - **General → Default branch:** `develop`.
   - **Collaborators:** invitar a los 13 con permiso **Write**.
   - **Branches → Add rule** para `main` y `develop`: exigir Pull Request (si el repo es público; en privado gratuito no está disponible, entonces es una regla de palabra).

Si Git dice *detected dubious ownership*:
```
git config --global --add safe.directory D:/Proyectos/Unity/VisorArquitecturaMR
```

---

## B. Empezar a trabajar (cada integrante)

1. Instalar Unity **6000.3.26f1**, Git y Git LFS (`git lfs install`).
2. Clonar el repo del equipo y cambiarse a la rama de su grupo:
   ```
   git clone https://github.com/Junior-Ray/VisorArquitecturaMR-Equipo.git
   cd VisorArquitecturaMR-Equipo
   git switch feature/minimapa-pisos
   ```
3. Unity Hub → **Add → Add project from disk** → la carpeta clonada (la primera vez tarda varios minutos).
4. Abrir la escena `Assets/_Recovery/0 (1).unity`, dar **Play**, **hacer clic dentro de la pestaña Game** (si no, el teclado no llega) y presionar **1**.
   Controles: WASD caminar · clic derecho + mouse mirar · **M** maqueta · **V** dron · **N** siguiente piso · **TAB** menú.
5. Leer su archivo en `Docs/Equipo/` y completar **solo** los `TODO` de su archivo.

Cada día:
```
git pull
# ... trabajar ...
git add Assets/Features/<SuCarpeta>
git commit -m "G3: FloorTracker con histéresis"
git push
```

Reglas: no tocar los archivos originales del visor ni guardar la escena; no subir .glb nuevos; el coordinador abre el Pull Request de la rama del grupo hacia `develop`.
