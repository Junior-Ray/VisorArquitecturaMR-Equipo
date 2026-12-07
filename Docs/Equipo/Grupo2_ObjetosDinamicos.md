# Grupo 2 – Objetos por texto o voz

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

## Parte B – Específico del Grupo 2: Objetos por texto o voz

**Rama:** `feature/objetos-dinamicos` · **Carpeta:** `Assets/Features/ObjetosDinamicos/` · **Coordinador:** Integrante 5 · **Integrantes:** 5

### B1. Objetivo

El usuario escribe o dice «colocar silla», «poner mesa», «eliminar último» y el objeto aparece **apoyado en el piso** del .glb cargado. **Texto es obligatorio; voz es la segunda capa.**

Flujo: **Botón / texto / voz → `ObjetosDinamicos.EjecutarTexto()` → Intérprete → Catálogo → Colocador → objeto hijo de `ContenedorModelo/ObjetosAgregados`**.

### B2. Lo que deben saber del visor

- Se coloca solo en **Peatón o Dron**. En Maqueta el visor apaga los colliders del edificio (la base ya muestra un mensaje si lo intentan).
- `RayoPuntero` da el rayo del mando derecho, o del mouse en el Editor.
- **Cuidado con el teclado en el Editor:** el visor usa W A S D E Q C Espacio **M** V N TAB y 1–9. Si escriben «mesa» en un campo de texto, la **M** activa la maqueta. Para la demo usen **botones rápidos**; si de verdad necesitan escribir, el coordinador pide al coordinador general el bloqueo de atajos.
- Un Canvas *Screen Space* **no se ve en las gafas**: el panel va en *World Space*.

### B3. Archivos del grupo (ya existen en la rama)

| Archivo | Dueño | Estado en la base |
|---|---|---|
| `CatalogoObjetos.cs` | Integrante 1 | `Buscar()` solo busca por id: falta sinónimos y plural. `BuscarPorId()` listo. Falta **crear el asset** |
| `InterpreteComandos.cs` | Integrante 2 | `TODO`: devuelve siempre `Desconocido` |
| `VozEditor.cs` | Integrante 4 | `TODO`: esqueleto con `#if` para Windows |
| `ColocadorObjetos.cs` | Integrante 3 | `TODO`. Ya trae `ObtenerRaiz()` que crea `ObjetosAgregados` |
| `ObjetosDinamicos.cs` | Integrante 5 | **Ya conectado**: `EjecutarTexto()` llama al intérprete y al colocador, y muestra mensajes. Falta el panel |
| `Resources/ObjetosDinamicos/` | Integrante 1 | Aquí va `CatalogoObjetos.asset` y los prefabs |

**Prueba rápida sin UI:** cualquier script puede llamar `ObjetosDinamicos.Instancia.EjecutarTexto("colocar silla")`. El resultado aparece en la consola y en la barra de estado.

### B4. Tareas por integrante

#### Integrante 1 – Catálogo y diccionario
- **Hace:** 6 a 8 prefabs low-poly a escala real (silla, mesa, sofá, cama, planta, lámpara, banca, estante). Fuente CC0: Kenney Furniture Kit.
- **Reglas de cada prefab:** pivote en la base, máx. ~1 500 triángulos, 1 material URP/Lit, un **BoxCollider** simple.
- **Crea el asset:** clic derecho en `Resources/ObjetosDinamicos` → **Create → Visor → Catalogo Objetos** → nombre exacto **`CatalogoObjetos`** → llenar id (minúsculas, sin tildes), sinónimos y prefab.
- **Completa** `Buscar()` para que encuentre también por sinónimos y sin la «s» final.
- **Recibe:** nada. Puede empezar ya.
- **Entrega a:** Integrantes 2 y 3 → el asset con prefabs.
- **Terminado cuando:** desaparece el aviso *"Falta el asset… CatalogoObjetos"*.

#### Integrante 2 – Intérprete de comandos
- **Hace:** completar `InterpreteComandos.Interpretar()`:
  1. Minúsculas, sin tildes, sin signos.
  2. Quitar artículos y relleno («un», «una», «el», «la», «por favor»).
  3. Verbo → acción: colocar/poner/agregar/añadir → `Colocar`; eliminar/borrar/quitar + «último» → `EliminarUltimo`; + «todo» → `EliminarTodo`; girar/rotar → `Rotar`.
  4. Objeto con `catalogo.Buscar(palabra)` → `idObjeto` = id de la entrada.
- **Prueba:** lista de 20 frases con su resultado esperado (incluyan frases como las diría la voz: sin tildes, con «eh», en plural).
- **Recibe:** catálogo del Integrante 1 (mientras tanto, uno de prueba con cubos).
- **Entrega a:** Integrantes 4 y 5 → intérprete probado.
- **Terminado cuando:** las 20 frases dan el resultado esperado.

#### Integrante 3 – Colocación
- **Hace:** completar `ColocadorObjetos`:
  1. Raycast con `RayoPuntero`; si no toca piso, punto 2 m frente a `CamaraPrincipal` bajado al piso.
  2. Solo superficies con `normal.y > 0.7`.
  3. Apoyar por la base y orientar hacia el usuario.
  4. Instanciar bajo `ObtenerRaiz()`, guardar en la lista `colocados`.
  5. `EliminarUltimo`, `EliminarTodo`, `RotarUltimo(90)`.
- **Recibe:** prefabs del Integrante 1 (mientras tanto, cubos).
- **Entrega a:** Integrante 5.
- **Terminado cuando:** en los 2 .glb el objeto queda apoyado, en ambos pisos, sin flotar ni hundirse.

#### Integrante 4 – Voz
- **Hace:** completar `VozEditor.cs` con `DictationRecognizer` (solo Windows; activar Windows → Privacidad → Voz → reconocimiento de voz en línea). Tecla **K** para empezar/detener. Al reconocer una frase: `ObjetosDinamicos.Instancia.EjecutarTexto(frase)`. Mostrar en el panel lo que se escuchó.
- **Investiga (siguiente etapa, no entregable):** voz en Quest con Meta Voice SDK + Wit.ai: qué requiere (cuenta, token, internet, español en vista previa) y un plan corto.
- **Recibe:** intérprete del Integrante 2 (mientras tanto, la voz puede escribir lo escuchado en la consola).
- **Entrega a:** Integrante 5 → voz funcionando en el Editor + resumen de 1 página sobre voz en Quest.
- **Terminado cuando:** diciendo «colocar silla», «poner mesa» y «eliminar último» funciona en el Editor.

#### Integrante 5 (Coordinador) – Panel + integración
- **Hace:** panel World Space a la **derecha** del usuario (la izquierda es del minimapa del Grupo 3): botones «Silla», «Mesa», «Planta», «Sofá», «Deshacer», «Borrar todo», texto de respuesta y, solo en el Editor, un campo de texto. Tecla **O** para mostrar/ocultar.
- **Opcional:** sample **Spatial Keyboard** del XR Interaction Toolkit (Package Manager → XR Interaction Toolkit → Samples) para escribir en las gafas.
- **Además:** reunión corta diaria, revisar commits, Pull Request a `develop`, demo.
- **Recibe:** piezas de los integrantes 1, 2, 3 y 4.
- **Entrega a:** Coordinador general → Pull Request + video de 30 s.

### B5. Entregas dentro del grupo

| De | A | Qué | Cuándo |
|---|---|---|---|
| Coordinador | Todos | Revisar juntos los archivos de la base y repartir | Día 1, inicio |
| Integrante 1 | Integrantes 2 y 3 | `CatalogoObjetos.asset` + prefabs | Día 1 |
| Integrante 2 | Integrantes 4 y 5 | Intérprete probado | Día 1–2 |
| Integrante 3 | Integrante 5 | Colocador funcionando | Día 2 |
| Integrante 4 | Integrante 5 | Voz en el Editor + resumen voz en Quest | Día 2 |
| Coordinador | Coordinador general | Pull Request + video | Fin del Día 2 |

### B6. Entregas con otros grupos

| Con | Qué | Acuerdo |
|---|---|---|
| Grupo 1 | Ambos crean hijos de `ContenedorModelo` | G2 usa `ObjetosAgregados`, G1 usa `PersonasMaqueta`. Nadie borra lo del otro. Los objetos colocados también se verán en la maqueta |
| Grupo 3 | Espacio en la vista VR | El HUD del minimapa va **abajo a la izquierda**; el panel de G2 va a la **derecha**. No se tapan |
| Grupo 3 | Minimapa | Los objetos colocados aparecerán en el minimapa (es correcto) |
| Coordinador general | Bloqueo de teclado | Si necesitan escribir en el Editor sin que se active la maqueta, lo piden el Día 1 |

### B7. Decisiones abiertas (con propuesta)

- [ ] Lista final de objetos → máximo 8 para el avance.
- [ ] ¿Dónde aparece? → donde apunta el mando; si no toca piso, frente al usuario.
- [ ] ¿Bloquean el paso? → Sí (BoxCollider).
- [ ] Voz en las gafas → **siguiente etapa** con Meta Voice SDK + Wit.ai (cuenta, token e internet; español en vista previa). No es entregable del avance.

### B8. Recomendaciones

- Hagan funcionar **un solo objeto** de punta a punta (botón «Silla» → silla en el piso) antes de ampliar el catálogo.
- El intérprete es puro texto: se puede avanzar sin el resto del grupo.
- En la demo usen **botones**; el texto y la voz como segunda parte.

### B9. Entregable final y presentación (5–7 min)

- [ ] Rama `feature/objetos-dinamicos` unida a `develop` mediante Pull Request.
- [ ] Demo: botones y texto en la casa de 2 pisos, «eliminar último»; luego el edificio de 4 pisos.
- [ ] Lista de objetos y sinónimos, triángulos por objeto.

| Bloque | Tiempo | Qué |
|---|---|---|
| Enfoque | 1 min | Flujo Texto/Voz → Intérprete → Catálogo → Colocación |
| Demo | 2–3 min | Botones, texto y voz (si funciona) en ambos .glb |
| Ligereza | 1 min | Triángulos, colliders simples, nada por frame |
| Reparto | 30 s | Qué hizo cada uno |
| Dificultades y siguiente paso | 1 min | Voz en Quest, teclado en VR |
