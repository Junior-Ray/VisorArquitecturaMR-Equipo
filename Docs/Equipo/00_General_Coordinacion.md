# Coordinación general – Visor Arquitectura MR

**Repositorio del equipo:** https://github.com/Junior-Ray/VisorArquitecturaMR-Equipo
**Coordinador general:** Integrante 5 del Grupo 3

| Grupo | Integrantes | Funcionalidad | Coordinador | Rama | Carpeta |
|---|---|---|---|---|---|
| 1 | 5 | Personas estáticas en Modo Maqueta | Integrante 5 | `feature/personas-maqueta` | `Assets/Features/PersonasMaqueta/` |
| 2 | 5 | Objetos por texto (obligatorio) y voz (plus) | Integrante 5 | `feature/objetos-dinamicos` | `Assets/Features/ObjetosDinamicos/` |
| 3 | 5 | Minimapa + barra de pisos en Modo Peatón | Integrante 5 | `feature/minimapa-pisos` | `Assets/Features/MinimapaPisos/` |

Cada grupo tiene su `.md` con la **Parte A** (indicaciones generales, iguales para todos) y la **Parte B** (lo específico del grupo).

## 1. Estado del repositorio

- [x] Copia propia con el historial completo. `main` = original sin cambios.
- [x] `develop` (rama por defecto) = original + base del equipo, commit a tu nombre.
- [x] 3 ramas de grupo creadas desde `develop`.
- [x] Archivos LFS subidos.
- [x] Base probada en Unity 6000.3.26f1: la casa de 2 pisos carga y el Modo Maqueta funciona.

## 2. Pendientes del coordinador general antes de repartir

- [ ] **Settings → Collaborators:** invitar a los 13 con permiso **Write**.
- [ ] **Settings → Branches:** regla para `main` y `develop` que exija Pull Request.
- [ ] Enviar a cada grupo el enlace del repo y su `.md`.
- [ ] Nombrar a los coordinadores del Grupo 1 y del Grupo 2 (en ambos, el Integrante 5).
- [ ] Conseguir 1–2 .glb reales de Arquitectura y compartirlos por Drive.
- [ ] Confirmar la fecha de presentación y poner fechas reales a los días.
- [ ] Limpieza pequeña en `develop` (un solo commit):
  - Agregar `.vscode/` al `.gitignore`.
  - Confirmar el borrado de `Assets/_Recovery/VisorArquitecturaManager_Monolito_OK.cs.bak.meta` (Unity lo borra al abrir porque el `.bak` no existe).

## 3. Qué se pasan los grupos entre sí

| De → A | Qué | Cuándo |
|---|---|---|
| Coordinador general → Todos | Enlace del repo + `.md` de cada grupo | Día 0 |
| Coordinador general → Todos | .glb reales por Drive | Día 2 |
| Cualquier grupo → Coordinador general | Pedido de un dato nuevo en la API o del bloqueo de teclado | Cuando surja (idealmente Día 1) |
| G1 ↔ G2 | Ambos usan hijos de `ContenedorModelo`: `PersonasMaqueta` (G1) y `ObjetosAgregados` (G2). Nadie borra lo del otro | Acuerdo fijo |
| G2 ↔ G3 | Espacio en VR: HUD de G3 **abajo a la izquierda**, panel de G2 a la **derecha** | Acuerdo fijo |
| G1 → Coordinador general | Pull Request + video | Fin del Día 2 |
| G2 → Coordinador general | Pull Request + video | Fin del Día 2 |
| G3 → Coordinador general | Pull Request + video | Fin del Día 2 |
| Coordinador general → Todos | `develop` unido; cada coordinador hace `git merge origin/develop` en su rama | Después de cada unión |
| Los 3 → Coordinador general | Diapositivas con el formato común | Antes del ensayo |

Teclas reservadas para pruebas: **P** (G1) · **O**, **K** (G2) · **F1–F4** (G3). El visor ya usa W A S D E Q C Espacio M V N TAB y 1–9.

## 4. Cronograma

1. **Día 0 – Arranque:** todos instalan, clonan, se cambian a su rama y prueban la tecla 1. Cada grupo revisa sus archivos.
2. **Día 1 – Desbloquear:** catálogos creados (G1, G2), `FloorTracker` simple y huecos del HUD (G3). Cada uno empieza los `TODO` de su archivo.
3. **Día 2 – Integrar:** cada grupo une sus piezas en su rama, prueba con los 2 .glb y abre su Pull Request. El coordinador general une en `develop`.
4. **Día 3 – Gafas y ensayo:** APK desde `develop` con las 3 funciones, prueba en Quest con un modelo real, videos de respaldo, ensayo de 5–7 min por grupo.

## 5. Revisión de cada Pull Request (coordinador general)

- [ ] Solo trae archivos de la carpeta del grupo (pestaña **Files changed** en GitHub).
- [ ] No toca `ProjectSettings/`, la escena, los archivos originales del visor, la API ni `_Comun`.
- [ ] Tras unirlo, `develop` compila y las teclas 1 y 2 siguen funcionando.
- [ ] Viene con su video de 30 s.

## 6. Formato común de presentación (5–7 min por grupo)

| Bloque | Tiempo | Qué |
|---|---|---|
| Enfoque técnico | 1 min | Cómo funciona con cualquier .glb y dónde se conecta (API, eventos, carpeta) |
| Demo | 2–3 min | En vivo o video: casa de 2 pisos y edificio de 4 pisos, sin cambiar código |
| Ligereza | 1 min | Triángulos, resolución, frecuencia de cálculo, FPS |
| Reparto | 30 s | Qué hizo cada integrante |
| Dificultades y siguiente paso | 1 min | Bloqueos reales y lo que sigue |

## 7. Recomendaciones

- **Desbloquear primero:** los catálogos (G1, G2), `FloorTracker` y los huecos del HUD (G3) son lo que los demás esperan. Que salgan el Día 1, aunque sean simples.
- **Reunión de 15 min por grupo cada día:** qué terminé, qué hago hoy, qué me bloquea. Los coordinadores te pasan solo los bloqueos.
- **Graben los videos de respaldo apenas algo funcione.**
- **No absorbas el trabajo de otros:** si alguien se atrasa, el coordinador reparte dentro del grupo antes de escalarlo.
