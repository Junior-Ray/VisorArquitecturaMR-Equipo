# Grupo 3 – Minimapa e indicador de pisos

Este documento es una **guía**: tiene dos partes, **A** (indicaciones generales, iguales para los 3 grupos) y **B** (lo específico de este grupo). Cada grupo puede ajustar el reparto interno si lo necesita, pero sin cambiar los contratos (nombres de archivos, clases y funciones).

## Parte A – Indicaciones generales (iguales para los 3 grupos)

**Repositorio del equipo:** https://github.com/Junior-Ray/VisorArquitecturaMR-Equipo
**Coordinador general:** Integrante 5 del Grupo 3

### A1. Instalar (una sola vez)

| Herramienta | Detalle |
|---|---|
| Unity Hub + **Unity 6000.3.26f1** | Versión exacta. Si el Hub no la muestra: Installs → Install Editor → Archive. **No usar otra versión** |
| Git + **Git LFS** | Después de instalar, ejecutar una vez: `git lfs install` |
| VS Code + extensión Unity | O Visual Studio Community. Elegirlo en Unity: Edit → Preferences → External Tools |
| GitHub Desktop (opcional) | Si prefieren no usar la consola |

Solo 1 persona por grupo instala además el módulo **Android Build Support** (para compilar el APK de las gafas).

### A2. Clonar y abrir

```
git clone https://github.com/Junior-Ray/VisorArquitecturaMR-Equipo.git
cd VisorArquitecturaMR-Equipo
git switch <rama-de-su-grupo>
```

1. Unity Hub → **Add → Add project from disk** → la carpeta clonada. Verificar que al lado diga **6000.3.26f1**.
2. La primera apertura tarda varios minutos.
3. En la ventana Project: `Assets/_Recovery` → doble clic en **`0 (1)`** (la escena del visor). Si la jerarquía dice "Untitled", no están en la escena correcta.

### A3. Probar que todo funciona

1. **Play** (▶).
2. **Clic dentro de la pestaña Game** (si no, el teclado no llega al juego).
3. **1** = casa de 2 pisos · **2** = edificio de 4 pisos.
4. Controles: **WASD** caminar · **clic derecho + mouse** mirar · **M** maqueta · **V** dron · **N** siguiente piso · **TAB** menú.

Señal de que cargó: aparece `Contenedor_Arquitectura` en la jerarquía.

Avisos **amarillos** normales al inicio (desaparecen cuando cada grupo complete su parte):
- `[G1 Personas] Falta el asset ... CatalogoPersonas`
- `[G2 Objetos] Falta el asset ... CatalogoObjetos`
- `warning CS0414 ... is assigned but its value is never used`

Lo que importa son los mensajes **rojos**: esos se avisan al coordinador.

### A4. Lo que ya trae la base (úsenlo, no lo copien)

| Qué | Dónde | Para qué |
|---|---|---|
| `VisorArquitecturaManager.Instancia` | `Assets/Scripts/VisorArquitectura/VisorArquitecturaManager.API.cs` | Leer el estado del visor |
| `.ModeloCargado`, `.ModoActual` | API | ¿Hay modelo? ¿Peatón, Dron o Maqueta? |
| `.ContenedorModelo` | API | Raíz del edificio. Lo que sea hijo se escala con la maqueta y se borra al cargar otro .glb |
| `.LimitesModelo` | API | Caja del edificio (escala 1:1, base en Y = 0) |
| `.NivelesEdificio` | API | Pisos detectados, de abajo hacia arriba (`Count` = total) |
| `.OrigenJugador`, `.CamaraPrincipal` | API | Pies y cabeza del usuario |
| `.RayoPuntero` | API | Rayo del mando derecho (o del mouse en el Editor) |
| `.MostrarMensaje("...")` | API | Mensaje en la barra de estado del menú |
| `VisorEventos.OnModeloListo` | `Assets/Features/_Comun/VisorEventos.cs` | Avisa cuando terminó de cargar un .glb |
| `VisorEventos.OnModoCambiado` | idem | Avisa al cambiar de modo |
| Teclas 1–9 | `Assets/Features/_Comun/CargadorModeloPrueba.cs` | Cargar .glb de prueba en el Editor |

Si necesitan un dato del visor que no está en la API, **pídanlo al coordinador general**: él lo agrega. Nadie más modifica la API ni `_Comun`.

### A5. Reglas

1. Cada quien edita **solo su archivo** dentro de la carpeta de su grupo.
2. No se modifican los archivos originales del visor (`VisorArquitecturaManager*.cs`) ni se **guarda la escena**. Los módulos se crean solos al dar Play.
3. No se suben .glb nuevos ni modelos pesados sin preguntar. Los modelos reales se comparten por Drive.
4. No cambien el nombre ni los parámetros de las funciones del contrato sin avisar al coordinador: otros dependen de ellas.
5. Teclas libres para pruebas: **P** (G1) · **O** y **K** (G2) · **F1–F4** (G3). Ninguna otra sin avisar.
6. Nada pesado cada frame: cálculos cada 0.1 s, sin `Find` dentro de `Update`, sin sombras, modelos low-poly.

### A6. Git del día a día

```
git pull                                   # al empezar
# ... trabajar en Unity / VS Code ...
git status                                 # revisar qué cambió
git add Assets/Features/<SuCarpeta>        # SOLO su carpeta (nunca "git add .")
git commit -m "G3: FloorTracker con histéresis"
git pull                                   # por si un compañero subió algo
git push
```

- Al abrir Unity, `git status` mostrará cambios que **no son suyos** (por ejemplo `ProjectSettings/QualitySettings.asset` o `OpenXR Package Settings.asset`). **No los suban.** Para descartarlos: `git restore <archivo>`.
- Si `git push` dice *rejected*: hagan `git pull` y repitan `git push`.
- Si `git pull` muestra un conflicto en un archivo que no es suyo, no lo resuelvan solos: avisen al coordinador.

### A7. Cómo llega el trabajo a `develop`

1. Los integrantes suben a la **rama de su grupo**.
2. El **coordinador** abre en GitHub un **Pull Request**: base `develop` ← `feature/<grupo>`.
3. El coordinador general lo revisa y lo une.
4. Después de cada unión, el coordinador actualiza la rama del grupo:
   ```
   git switch feature/<grupo>
   git pull
   git merge origin/develop
   git push
   ```

Checklist del coordinador antes del Pull Request:
- [ ] Compila sin errores rojos.
- [ ] Funciona con los 2 .glb de prueba sin cambiar código.
- [ ] Solo hay archivos de la carpeta del grupo.
- [ ] Video de 30 s de la demo.

### A8. "Terminado" significa

Compila · funciona con la casa de 2 pisos **y** el edificio de 4 pisos sin tocar código · está subido a la rama del grupo · el compañero que lo necesita ya lo probó.

---

## Parte B – Específico del Grupo 3: Minimapa e indicador de pisos

**Rama:** `feature/minimapa-pisos` · **Carpeta:** `Assets/Features/MinimapaPisos/` · **Coordinador:** Integrante 5 · **Integrantes:** 5

### B1. Objetivo

En **Modo Peatón**, abajo a la izquierda de la vista: un **minimapa** de la planta actual con una **flecha** del usuario, y una **barra de pisos** con tantos segmentos como pisos tenga el .glb, resaltando el actual. Todo se adapta solo.

### B2. Lo que deben saber del visor

- `NivelesEdificio` ya trae los pisos ordenados de abajo hacia arriba. Cada punto está 0.12 m sobre su losa.
- `OrigenJugador.position.y` = altura de los pies.
- El visor solo cambia su piso interno con la tecla **N** (salto), **no al subir escaleras**. Por eso calculamos el piso por altura.
- `nivelesEdificio` une niveles a menos de 1.6 m: un entrepiso puede no contar. Es un límite a mencionar.
- Un Canvas *Screen Space* **no se ve en las gafas**: el HUD va en *World Space*, hijo de la cámara. Referencia: `InicializarVinetaConfort()` en `VisorArquitecturaManager.Locomotion.cs`.

### B3. Archivos del grupo (ya existen en la rama)

| Archivo | Dueño | Estado en la base |
|---|---|---|
| `MinimapaPisos.cs` | Integrante 5 | **Listo**: al dar Play crea un objeto con las 5 piezas |
| `FloorTracker.cs` | Integrante 1 | Propiedades y eventos listos; `TODO` el cálculo |
| `FloorUI.cs` | Integrante 2 | Ya escucha los eventos; `TODO` `Construir()` y `Resaltar()` |
| `HUDMinimapa.cs` | Integrante 3 | `TODO`: crear el Canvas, asignar `ZonaMapa` y `ZonaBarra`, visibilidad |
| `MarcadorJugador.cs` | Integrante 4 | `TODO`: flecha del usuario sobre el mapa |
| `MinimapaCamara.cs` | Integrante 5 | Ya escucha los eventos; `TODO` cámara y Render Texture |

Contrato que todos usan (no cambiar sin avisar):

```csharp
FloorTracker.PisoActual          // int, 0 = planta baja
FloorTracker.TotalPisos          // int
FloorTracker.AlturaPisoActual    // float, Y de la losa del piso actual
FloorTracker.PosicionNormalizada // Vector2, 0..1 en X y Z dentro de LimitesModelo
FloorTracker.Yaw                 // float, grados, 0 = +Z del mundo
FloorTracker.OnPisosDetectados   // event Action<int total>
FloorTracker.OnPisoCambiado      // event Action<int piso>
HUDMinimapa.Instancia.ZonaMapa   // RectTransform: minimapa + flecha
HUDMinimapa.Instancia.ZonaBarra  // RectTransform: segmentos de pisos
```

### B4. Tareas por integrante

#### Integrante 1 – FloorTracker (va primero: los demás dependen de él)
- **Hace:**
  1. En `AlCargarModelo`: `TotalPisos = max(1, NivelesEdificio.Count)`, `PisoActual = 0`, disparar `OnPisosDetectados`.
  2. En `Update`, cada 0.1 s: candidato = último nivel con `niveles[i].y - 0.12 <= pies.y + 0.5`.
  3. **Histéresis:** cambiar solo si el candidato se mantiene 0.3 s → actualizar `AlturaPisoActual` y disparar `OnPisoCambiado`.
  4. `PosicionNormalizada` con `Mathf.InverseLerp` en X y Z sobre `LimitesModelo`.
  5. `Yaw` con el `forward` de `CamaraPrincipal` proyectado al plano.
- **Recibe:** la API (ya existe).
- **Entrega a:** Integrantes 2, 3, 4 y 5.
- **Consejo:** sube una versión **sin histéresis el Día 1** para desbloquear a todos, y mejórala después.
- **Terminado cuando:** un `Debug.Log` muestra «Piso 2 de 4» y cambia al subir la escalera, sin parpadear, en ambos .glb.

#### Integrante 2 – Barra de pisos
- **Hace:** completar `FloorUI.Construir(n)`: borrar segmentos viejos y crear **n** por código dentro de `ZonaBarra`, de abajo hacia arriba, con número. `Resaltar(p)`: cambiar color o tamaño del segmento p.
- **Recibe:** eventos del Integrante 1 y `ZonaBarra` del Integrante 3.
- **Mientras tanto:** Canvas propio de prueba y llamar `Construir(2)`, `Construir(5)` a mano.
- **Entrega a:** Integrante 5.
- **Terminado cuando:** con la casa salen 2 segmentos y con el edificio 4, sin cambiar nada.

#### Integrante 3 – HUD VR
- **Hace:**
  1. En `HUDMinimapa.Start()`: Canvas World Space hijo de `CamaraPrincipal`, abajo a la izquierda (posición local aprox. `(-0.16, -0.12, 0.45)`, escala `0.0005`; ajustar probando). Fondo, marco, `ZonaMapa` (cuadrada) y `ZonaBarra` (vertical).
  2. `AlCambiarModo`: visible solo en `ModoVisor.Peaton`.
  3. Que sea legible y no tape la vista (probarlo con el Integrante 4 en las gafas).
- **Recibe:** nada para empezar.
- **Entrega a:** Integrantes 2, 4 y 5 → `ZonaMapa` y `ZonaBarra` **el Día 1, aunque sean cajas vacías**.
- **Terminado cuando:** el HUD se ve en Peatón y desaparece en Dron y Maqueta.

#### Integrante 4 – Flecha del usuario y pruebas en gafas
- **Hace:**
  1. Completar `MarcadorJugador.cs`: una flecha (Image) dentro de `ZonaMapa`, posicionada con `PosicionNormalizada` y girada con `Yaw`. Sin capas nuevas.
  2. Ser el responsable de las **pruebas en la Quest**: instalar Android Build Support, compilar el APK desde la rama del grupo y probar todo el HUD en las gafas.
- **Recibe:** `ZonaMapa` (Integrante 3) y datos del Integrante 1 (mientras tanto, mover la flecha con valores de prueba).
- **Entrega a:** Integrante 5 → flecha funcionando + informe corto de la prueba en gafas (se lee, no tapa, no marea, FPS).
- **Terminado cuando:** la flecha sigue al usuario y gira con su mirada, en ambos .glb, y el APK corre en la Quest.

#### Integrante 5 (coordinador general) – Minimapa + integración
- **Hace:** completar `MinimapaCamara`:
  1. Cámara ortográfica hacia abajo → Render Texture 256×256, sin AudioListener, sombras ni postproceso.
  2. `orthographicSize` según el lado mayor de `LimitesModelo` (planta completa, norte fijo: así la flecha coincide con `PosicionNormalizada`).
  3. Altura = `AlturaPisoActual + 2.4`, `nearClipPlane` 0.05, `farClipPlane` ~2.6 (no se ven techo ni pisos superiores).
  4. Renderizar ~10 veces por segundo.
  5. RawImage dentro de `ZonaMapa`.
- **Además:** revisar y unir los Pull Requests de los 3 grupos.
- **Terminado cuando:** al subir de piso el mapa cambia solo y medimos FPS con y sin minimapa.

### B5. Entregas dentro del grupo

| De | A | Qué | Cuándo |
|---|---|---|---|
| Integrante 5 | Todos | Revisar juntos los archivos de la base y repartir | Día 1, inicio |
| Integrante 3 | Integrantes 2, 4 y 5 | `ZonaMapa` y `ZonaBarra` (aunque vacías) | Día 1 |
| Integrante 1 | Integrantes 2, 3, 4 y 5 | `FloorTracker` sin histéresis | Día 1 |
| Integrante 1 | Todos | `FloorTracker` con histéresis | Día 2 |
| Integrante 2 | Integrante 5 | `FloorUI` | Día 2 |
| Integrante 3 | Integrante 5 | HUD con visibilidad | Día 2 |
| Integrante 4 | Integrante 5 | Flecha + informe de prueba en Quest | Día 2–3 |
| Integrante 5 | develop | Pull Request del grupo + video | Fin del Día 2 |

### B6. Entregas con otros grupos

| Con | Qué | Acuerdo |
|---|---|---|
| Grupo 2 | Espacio en la vista VR | El HUD va **abajo a la izquierda**; el panel de G2 a la **derecha** |
| Grupo 2 | Minimapa | Los objetos que coloque G2 aparecerán en el mapa (correcto) |
| Grupo 1 | Ninguna | Las personas están ocultas en Peatón |
| Los 3 grupos | Pull Requests | El coordinador general (Integrante 5) los revisa y une en `develop` |

### B7. Decisiones abiertas (con propuesta)

- [ ] ¿Mapa fijo o que siga al usuario? → **Planta completa, norte fijo** para el avance.
- [ ] ¿HUD en la vista o en la muñeca izquierda? → En la vista; probar la muñeca si hay tiempo.
- [ ] ¿Se muestra en Dron? → No.

### B8. Recomendaciones

- El **Integrante 1 es el cuello de botella**: versión simple el Día 1.
- Prueben el corte del techo con el **edificio de 4 pisos**: si se ve la cubierta marrón, el `farClipPlane` está mal.
- En la demo muestren **N** (salto) y también **subir la escalera caminando**.

### B9. Entregable final y presentación (5–7 min)

- [ ] Rama `feature/minimapa-pisos` unida a `develop` mediante Pull Request.
- [ ] Demo: caminar, girar, subir; la barra y el mapa cambian; luego el edificio de 4 pisos.
- [ ] Medidas: resolución y frecuencia de la Render Texture, FPS con y sin minimapa.

| Bloque | Tiempo | Qué |
|---|---|---|
| Enfoque | 1 min | Contrato `FloorTracker` → `FloorUI` + minimapa, usando `NivelesEdificio` |
| Demo | 2–3 min | Casa de 2 pisos y edificio de 4 pisos |
| Ligereza | 1 min | 256×256 a ~10/s, piso cada 0.1 s, FPS |
| Reparto | 30 s | Qué hizo cada uno |
| Dificultades y siguiente paso | 1 min | Entrepisos, HUD en la muñeca, zoom |
