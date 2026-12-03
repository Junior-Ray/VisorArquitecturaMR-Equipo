# Coordinación general – Visor Arquitectura MR

Responsable: **Christian** (coordinador general + integrante 4 del Grupo 3)
Repositorio de trabajo: `VisorArquitecturaMR` (Unity **6000.3.26f1**, URP, Meta Quest). `PortalArquitecturaXR` no se toca.

| Grupo | Integrantes | Funcionalidad | Coordinador | Rama | Carpeta |
|---|---|---|---|---|---|
| 1 | 5 | Personas estáticas en Modo Maqueta | Integrante 5 | `feature/personas-maqueta` | `Assets/Features/PersonasMaqueta/` |
| 2 | 4 | Objetos por texto (obligatorio) y voz (plus) | Integrante 4 | `feature/objetos-dinamicos` | `Assets/Features/ObjetosDinamicos/` |
| 3 | 4 | Minimapa + barra de pisos en Modo Peatón | Christian | `feature/minimapa-pisos` | `Assets/Features/MinimapaPisos/` |

---

## 1. Repositorio del equipo (copia propia)

El original (`DahGhoul/VisorArquitecturaMR`) no da permisos, así que el equipo trabaja en **una copia propia** que ya incluye toda la base:

- Historial completo del original. `main` = el original sin cambios.
- `develop` = original + kit común + contratos de los 3 grupos + documentos + 2 .glb de prueba.
- Ramas `feature/personas-maqueta`, `feature/objetos-dinamicos`, `feature/minimapa-pisos` creadas desde `develop`.
- El original queda como remoto `upstream` (solo lectura, por si publican arreglos).

Lo que Christian hace antes de repartir:

- [ ] Abrir la copia con Unity 6000.3.26f1 y **verificar que compila** (Play → tecla 1 carga la casa de 2 pisos, tecla 2 el edificio de 4).
- [ ] Subirla a GitHub (ver `README_EQUIPO.md`) e invitar a los 13 con permiso **Write**.
- [ ] Enviar a cada grupo el enlace del repo del equipo y su `.md` (están en `Docs/Equipo/`).
- [ ] Conseguir 1 o 2 .glb reales de Arquitectura para la demo final (compartirlos por Drive, no por Git).

## 2. Kit común (ya incluido en `develop`)

| Archivo | Qué ofrece |
|---|---|
| `Assets/Scripts/VisorArquitectura/VisorArquitecturaManager.API.cs` | `Instancia`, `ModeloCargado`, `ModoActual`, `ContenedorModelo`, `LimitesModelo`, `NivelesEdificio`, `OrigenJugador`, `CamaraPrincipal`, `EscalaMaqueta`, `RayoPuntero`, `MostrarMensaje()` |
| `Assets/Features/_Comun/VisorEventos.cs` | `OnModeloListo(Transform contenedor)`, `OnModoCambiado(ModoVisor modo)` |
| `Assets/Features/_Comun/CargadorModeloPrueba.cs` | Teclas 1–9 cargan los .glb de `Assets/StreamingAssets` (solo Editor) |

**Solo Christian modifica estos 3 archivos.** Si un grupo necesita un dato más del visor, lo pide y se agrega en la API.

## 3. Reglas para todos

1. Nadie modifica los 6 archivos originales del visor (`VisorArquitecturaManager*.cs`).
2. Nadie guarda cambios en la escena. Cada módulo se crea solo con `[RuntimeInitializeOnLoadMethod]`.
3. Cada integrante sube solo archivos de **su** subcarpeta, dentro de la rama de su grupo.
4. No se suben .glb ni modelos pesados sin preguntar (los .fbx y .png van por Git LFS: `git lfs install`).
5. `git pull` al empezar cada día. Commits pequeños con mensaje claro: `G1: buscador de puntos con CheckCapsule`.
6. Antes del PR a `develop`, el coordinador comprueba: compila sin errores, funciona con los 2 .glb, no tocó archivos ajenos.

## 4. Lo que se cruza entre grupos

| Tema | Grupos | Acuerdo |
|---|---|---|
| Hijos de `ContenedorModelo` | G1, G2 | G1 usa un hijo `PersonasMaqueta`, G2 un hijo `ObjetosAgregados`. Nadie borra lo del otro |
| Objetos de G2 dentro de la maqueta | G1, G2 | Los objetos colocados también aparecerán en la maqueta junto a las personas: es deseado |
| Espacio en la vista VR | G2, G3 | G3 usa la esquina **inferior izquierda**. El panel de G2 va a la **derecha** o en la mano derecha |
| Teclas del Editor | Todos | Ya usadas: W A S D E Q C Espacio M V N TAB, 1–9. Libres para pruebas: **P** (G1), **O** y **K** (G2), **F1–F4** (G3). Ninguna tecla nueva sin avisar |
| Bloqueo de atajos al escribir | G2 → Christian | Si G2 necesita escribir con teclado en el Editor, Christian agrega una opción a la API (requiere cambiar 1 línea de `Locomotion.cs`, lo hace solo él) |
| Rendimiento | Todos | Nada pesado cada frame: cálculos cada 0.1 s, sin `Find` en `Update`, sin sombras, low-poly |

## 5. Qué recibe Christian de cada grupo

| De | Qué | Cuándo |
|---|---|---|
| Coordinador G1 | PR `feature/personas-maqueta` → `develop` + video de 30 s | Fin del Día 2 |
| Coordinador G2 | PR `feature/objetos-dinamicos` → `develop` + video de 30 s | Fin del Día 2 |
| Integrantes G3 | Sus scripts en la rama del grupo | Fin del Día 2 |
| Los 3 | Diapositivas con el formato común (5 bloques) | Antes del ensayo |

## 6. Cronograma

1. **Día 0 – Preparación:** repo del equipo en GitHub, todos instalan, clonan su rama y prueban la tecla 1.
2. **Día 1 – Portar:** cada uno completa los `TODO` de su archivo con lo que funcionó en su prototipo.
3. **Día 2 – Integrar:** cada grupo une sus piezas en su rama y abre el PR. Christian revisa y une en `develop`.
4. **Día 3 – Gafas y ensayo:** APK desde `develop`, prueba en Quest, videos de respaldo, ensayo de 5–7 min por grupo.

## 7. Pendientes generales

- [ ] Confirmar la **fecha de presentación** y poner días reales al cronograma.
- [ ] Subir el repo del equipo a GitHub e invitar a los 13.
- [ ] Verificar que el kit común compila (aún no se probó en Unity).
- [ ] Conseguir 1–2 .glb reales de Arquitectura para la demo final.
- [ ] Confirmar quién tiene la Quest y quién compila el APK de cada grupo.
- [ ] Definir con los de octavo si las personas también deben aparecer en Modo Dron (por ahora: solo Maqueta).

## 8. Sugerencias

- **Contrato primero, código después.** Las clases y funciones ya existen vacías en cada carpeta, con `TODO`. Así nadie espera a nadie: cada uno prueba con datos falsos hasta que llegue la pieza real.
- **Reunión diaria de 15 min por grupo**, con 3 preguntas: qué terminé, qué hago hoy, qué me bloquea. Los coordinadores te pasan solo los bloqueos.
- **Graba los videos de respaldo apenas funcione algo**, no el día de la presentación.
- **No absorbas el trabajo de otros.** Si alguien se atrasa, el coordinador reparte su parte dentro del grupo antes de escalarlo.
- **"Terminado" significa:** compila, funciona con los 2 .glb sin cambiar código y está en la rama del grupo.
