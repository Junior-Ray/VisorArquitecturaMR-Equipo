# Grupo 1 – Personas estáticas en Modo Maqueta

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

## Parte B – Específico del Grupo 1: Personas estáticas en Modo Maqueta

**Rama:** `feature/personas-maqueta` · **Carpeta:** `Assets/Features/PersonasMaqueta/` · **Coordinador:** Integrante 5 · **Integrantes:** 5

### B1. Objetivo

Al cargar **cualquier .glb**, aparecen personas low-poly apoyadas en sus pisos. Solo se ven en **Modo Maqueta** (tecla M) y giran, se escalan y se mueven junto con ella. Personas **estáticas**; la animación es solo un plus.

### B2. Lo que deben saber del visor

- Cuando llega `OnModeloListo`, el edificio está a escala 1:1 y **con colliders**: es el único momento en que los raycasts funcionan.
- Al entrar a Maqueta, el visor escala el edificio a 0.03 y **apaga sus colliders**. Al salir, **vuelve a encender todos**, incluidos los de los hijos. Por eso las personas **no llevan collider**.
- Las personas son hijas de `ContenedorModelo` (bajo un objeto `PersonasMaqueta`), así que se escalan y mueven solas con la maqueta y desaparecen al cargar otro .glb.

### B3. Archivos del grupo (ya existen en la rama)

| Archivo | Dueño | Estado en la base |
|---|---|---|
| `CatalogoPersonas.cs` | Integrante 1 | Listo. Falta **crear el asset** y los prefabs |
| `PuntoPersona.cs` | Integrante 2 | Listo |
| `BuscadorPuntosPersonas.cs` | Integrante 2 | `TODO`: devuelve lista vacía |
| `GeneradorPersonas.cs` | Integrante 3 | `TODO`: devuelve null |
| `PersonasMaqueta.cs` | Integrante 4 | **Ya conectado**: al cargar el modelo llama a Buscar y Generar; muestra/oculta según el modo. Falta tecla P y medir |
| `Resources/PersonasMaqueta/` | Integrante 1 | Aquí va `CatalogoPersonas.asset` y los prefabs |

### B4. Tareas por integrante

#### Integrante 1 – Catálogo de personas
- **Hace:** 4 a 6 prefabs (de pie, sentada, caminando en pose fija, conversando). Fuentes CC0: Kenney, Quaternius. Alternativa ligera: siluetas 2D en PNG sobre un Quad.
- **Reglas de cada prefab:** 1.70 m reales, pivote en los pies, máx. ~2 000 triángulos, 1 material URP/Lit, **sin collider**, sin sombras.
- **Crea el asset:** clic derecho en `Resources/PersonasMaqueta` → **Create → Visor → Catalogo Personas** → nombre exacto **`CatalogoPersonas`** → arrastrar los prefabs a su lista.
- **Recibe:** nada. Puede empezar ya.
- **Entrega a:** Integrante 3 (los prefabs) y Coordinador (tabla de triángulos).
- **Terminado cuando:** el aviso amarillo *"Falta el asset… CatalogoPersonas"* desaparece y los prefabs se ven proporcionados junto al edificio.

#### Integrante 2 – Puntos válidos sobre los pisos
- **Hace:** completar `BuscadorPuntosPersonas.Buscar()`:
  1. Rejilla sobre `limites` (cada ~1.5 m).
  2. `Physics.RaycastAll` hacia abajo desde encima del edificio.
  3. Aceptar `normal.y > 0.7`.
  4. Espacio libre con `Physics.CheckCapsule` (radio 0.25 m, alto 1.8 m).
  5. Solo alturas cercanas a algún valor de `niveles` (evita el techo exterior).
  6. Mezclar con `semilla`, devolver hasta `maximo` puntos repartidos entre pisos.
- **Recibe:** `LimitesModelo` y `NivelesEdificio` (ya los pasa `PersonasMaqueta.cs`).
- **Entrega a:** Integrante 3 → la lista de `PuntoPersona`.
- **Probar solo:** dibujar los puntos con `Debug.DrawRay` o esferitas temporales.
- **Terminado cuando:** con los 2 .glb hay puntos en cada piso, ninguno dentro de muros ni sobre el techo.

#### Integrante 3 – Generación
- **Hace:** completar `GeneradorPersonas.Generar()`: crear el hijo `PersonasMaqueta` bajo el contenedor, instanciar un prefab al azar en cada punto (posición de mundo), rotación al azar en Y, quitar colliders. Con `System.Random(semilla)` para que salga igual siempre.
- **Recibe:** puntos (Integrante 2) y prefabs (Integrante 1).
- **Mientras tanto:** prueba con `GameObject.CreatePrimitive(PrimitiveType.Capsule)` y puntos inventados.
- **Entrega a:** Integrante 4 → la raíz `PersonasMaqueta` (ya la usa `PersonasMaqueta.cs`).
- **Terminado cuando:** la misma semilla da siempre el mismo resultado y nadie flota.

#### Integrante 4 – Ciclo de vida y rendimiento
- **Hace:** en `PersonasMaqueta.cs` (la conexión ya está hecha):
  - Tecla **P** (solo Editor) para regenerar con otra semilla.
  - Medir en la ventana **Stats** del Game: triángulos y *batches* con y sin personas.
  - Confirmar que V (dron) y M otra vez las ocultan, y que cargar otro .glb no deja personas viejas.
- **Recibe:** las funciones de los integrantes 2 y 3.
- **Entrega a:** Coordinador → módulo probado + tabla de rendimiento.

#### Integrante 5 (Coordinador) – Integración, pruebas y plus
- **Hace:** reunión corta diaria, revisar que cada uno suba solo su archivo, probar con los 2 .glb + 1 real, Pull Request a `develop`, preparar la demo.
- **Plus (solo si todo lo anterior funciona):** `Animator` con un clip idle en 1–2 personas, *Culling Mode* = *Cull Completely*.
- **Entrega a:** Coordinador general → Pull Request + video de 30 s.

### B5. Entregas dentro del grupo

| De | A | Qué | Cuándo |
|---|---|---|---|
| Coordinador | Todos | Revisar juntos los archivos de la base y repartir | Día 1, inicio |
| Integrante 1 | Integrante 3 | `CatalogoPersonas.asset` + prefabs | Día 1 |
| Integrante 2 | Integrante 3 | `Buscar()` funcionando | Día 1–2 |
| Integrante 3 | Integrante 4 | `Generar()` funcionando | Día 2 |
| Integrante 4 | Coordinador | Módulo probado + medidas | Día 2 |
| Coordinador | Coordinador general | Pull Request + video | Fin del Día 2 |

### B6. Entregas con otros grupos

| Con | Qué | Acuerdo |
|---|---|---|
| Grupo 2 | Ambos crean hijos de `ContenedorModelo` | G1 usa `PersonasMaqueta`, G2 usa `ObjetosAgregados`. Nadie borra lo del otro. Los muebles de G2 también aparecerán en la maqueta junto a las personas: es deseado |
| Grupo 3 | Ninguna dependencia | Las personas están ocultas en Peatón, así que no aparecen en el minimapa |
| Coordinador general | API | Si necesitan otro dato del visor, se lo piden |
| Coordinador general | Modelos reales | El coordinador general comparte 1–2 .glb reales por Drive para la prueba final |

### B7. Decisiones abiertas (con propuesta)

- [ ] ¿Cuántas personas? → 1 cada ~15 m² de piso, máximo 30.
- [ ] ¿También en el exterior (terreno)? → Sí, si el punto está a la altura de planta baja.
- [ ] ¿Siluetas 2D o modelos 3D? → Decidir el Día 1 según lo que consiga el Integrante 1.

### B8. Recomendaciones

- Empiecen con **cápsulas de 1.70 m**: si las cápsulas quedan bien puestas, cambiar a personas es trivial.
- Prueben primero el edificio de **4 pisos**: ahí se ven los errores de techo y pisos superiores.
- Usen siempre la **misma semilla** en la demo.

### B9. Entregable final y presentación (5–7 min)

- [ ] Rama `feature/personas-maqueta` unida a `develop` mediante Pull Request.
- [ ] Demo: tecla 1 → M → personas en los pisos → girar/escalar; luego tecla 2 sin tocar código.
- [ ] Tabla de triángulos por figura y total.

| Bloque | Tiempo | Qué |
|---|---|---|
| Enfoque | 1 min | Raycasts + `NivelesEdificio`, sin configurar nada por edificio |
| Demo | 2–3 min | Casa de 2 pisos y edificio de 4 pisos |
| Ligereza | 1 min | Triángulos, sin colliders ni sombras |
| Reparto | 30 s | Qué hizo cada uno |
| Dificultades y siguiente paso | 1 min | Animación, más poses |
