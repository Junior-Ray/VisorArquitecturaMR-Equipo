# Grupo 3 – Minimapa e indicador de pisos (4 integrantes)

**Coordinador:** Christian (Integrante 4) · **Rama:** `feature/minimapa-pisos` · **Carpeta:** `Assets/Features/MinimapaPisos/`

## Objetivo

En **Modo Peatón 1:1**, abajo a la izquierda del campo de visión: un **minimapa** de la planta actual con una flecha que muestra dónde está y hacia dónde mira el usuario, y una **barra de pisos** con tantos segmentos como pisos tenga el .glb, resaltando el actual. Todo se adapta solo a cualquier .glb.

## Cómo funciona el visor (lo que necesitan saber)

- `NivelesEdificio` ya trae los pisos detectados, ordenados de abajo hacia arriba. `Count` = total de pisos. Cada punto está 0.12 m sobre su losa.
- `OrigenJugador.position.y` es la altura de los pies del usuario.
- El visor solo cambia su piso interno con la tecla **N** (teletransporte), **no al subir escaleras**. Por eso calculamos el piso por altura.
- `LimitesModelo` es la caja del edificio a escala 1:1, con la base en Y = 0.
- `nivelesEdificio` une niveles a menos de 1.6 m: un entrepiso puede no contar como piso. Es un límite a mencionar.
- Un Canvas en *Screen Space* **no se ve en las gafas**. El HUD va en *World Space*, hijo de la cámara (como la viñeta del visor: `InicializarVinetaConfort` en `Locomotion.cs`).

## Antes de empezar (todos)

- [ ] Unity 6000.3.26f1, Git + Git LFS, VS Code con la extensión Unity.
- [ ] Clonar el **repositorio del equipo** (no el original), cambiar a `feature/minimapa-pisos`, abrir `Assets/_Recovery/0 (1).unity`.
- [ ] Play, tecla **1** (2 pisos) y **2** (4 pisos). Subir la escalera con WASD y probar **N**.

---

## Contrato (ya está en `Assets/Features/MinimapaPisos/`)

Los archivos ya existen en la carpeta del grupo con funciones vacías y comentarios `TODO`; compilan desde el primer momento. Este bloque es solo un resumen: **no cambien nombres ni parámetros sin avisar al coordinador.**

`MinimapaPisos.cs` (Christian) se crea solo al dar Play y agrega las 4 piezas: `FloorTracker`, `HUDMinimapa`, `MinimapaCamara`, `FloorUI`. Ninguna pieza se crea por su cuenta.

```csharp
// FloorTracker.cs  (Integrante 1) – lo agrega MinimapaPisos.cs
public class FloorTracker : MonoBehaviour
{
    public static int PisoActual { get; private set; }          // 0 = planta baja
    public static int TotalPisos { get; private set; }
    public static float AlturaPisoActual { get; private set; }  // Y de la losa del piso actual (mundo)
    public static Vector2 PosicionNormalizada { get; private set; } // 0..1 en X y Z dentro de LimitesModelo
    public static float Yaw { get; private set; }               // grados, 0 = +Z del mundo

    public static event System.Action<int> OnPisosDetectados;   // total
    public static event System.Action<int> OnPisoCambiado;      // nuevo piso
}

// HUDMinimapa.cs  (Integrante 3) – crea el Canvas World Space y entrega los huecos
public class HUDMinimapa : MonoBehaviour
{
    public static HUDMinimapa Instancia { get; private set; }
    public RectTransform ZonaMapa { get; private set; }    // RawImage del minimapa + flecha
    public RectTransform ZonaBarra { get; private set; }   // segmentos de pisos
}

// FloorUI.cs  (Integrante 2)
public class FloorUI : MonoBehaviour
{
    public void Construir(int totalPisos) { }   // crea N segmentos dentro de ZonaBarra
    public void Resaltar(int piso) { }
}

// MinimapaCamara.cs  (Integrante 4 – Christian)
public class MinimapaCamara : MonoBehaviour
{
    public RenderTexture Textura { get; private set; }   // 256x256
}
```

---

## Tareas por integrante

### Integrante 1 – FloorTracker (el que más bloquea: va primero)

- **Hace:**
  1. Al recibir `VisorEventos.OnModeloListo`: lee `NivelesEdificio`, guarda `TotalPisos` y dispara `OnPisosDetectados`.
  2. Cada 0.1 s (no cada frame): piso candidato = el último nivel con `niveles[i].y - 0.12 <= pies.y + 0.5`.
  3. **Histéresis:** el piso solo cambia si el candidato se mantiene 0.3 s. Así no parpadea en la escalera.
  4. Calcula `PosicionNormalizada` con `Mathf.InverseLerp` sobre `LimitesModelo.min/max` en X y Z, y `Yaw` con el `forward` de `CamaraPrincipal` proyectado al plano.
  5. Si `NivelesEdificio.Count == 0`, usa 1 piso (no rompe).
- **Recibe:** el kit común (ya existe).
- **Entrega a:** Integrantes 2, 3 y 4 → `FloorTracker` funcionando.
- **Terminado cuando:** un texto de prueba muestra «Piso 2 de 4» y cambia al subir la escalera, sin parpadear, en ambos .glb.

### Integrante 2 – Barra de pisos (FloorUI)

- **Hace:** al recibir `OnPisosDetectados(n)` borra los segmentos viejos y crea **n** por código, de abajo hacia arriba, con su número. Con `OnPisoCambiado(p)` resalta el segmento p (color o tamaño).
- **Recibe:** eventos del Integrante 1 y `ZonaBarra` del Integrante 3. Mientras tanto: su propio Canvas de prueba y un botón que simula 2, 3 o 5 pisos.
- **Entrega a:** Christian.
- **Terminado cuando:** con la casa (2) y el edificio (4) aparece la cantidad correcta sin cambiar nada.

### Integrante 3 – HUD VR, flecha y pruebas en gafas

- **Hace:**
  1. `HUDMinimapa`: Canvas World Space hijo de `CamaraPrincipal`, abajo a la izquierda (por ejemplo posición local `(-0.16, -0.12, 0.45)`, escala 0.0005; ajustar probando). Fondo, marco, `ZonaMapa` y `ZonaBarra`.
  2. **Flecha del usuario** dibujada en la UI encima del mapa, movida con `PosicionNormalizada` y girada con `Yaw`. Sin capas nuevas (no se toca `TagManager`).
  3. Visible solo en Modo Peatón (`VisorEventos.OnModoCambiado`).
  4. Compilar el APK y probar en la Quest: que se lea, que no tape la vista, que no maree.
- **Recibe:** datos del Integrante 1 (mientras tanto, un punto que se mueve solo).
- **Entrega a:** Integrantes 2 y 4 → los huecos `ZonaMapa` y `ZonaBarra` (Día 1, aunque sean cajas vacías).
- **Terminado cuando:** el HUD se ve en las gafas en Peatón y desaparece en Dron y Maqueta.

### Integrante 4 (Christian) – Minimapa + integración

- **Hace:** `MinimapaCamara`:
  1. Cámara ortográfica mirando hacia abajo, a una Render Texture de 256x256, sin AudioListener, sin sombras ni postproceso.
  2. `orthographicSize` según el lado mayor de `LimitesModelo` (planta completa, norte fijo; así la flecha coincide con `PosicionNormalizada`).
  3. Altura = `AlturaPisoActual + 2.4` m, `nearClipPlane` 0.05 y `farClipPlane` ~2.6 m: no se ven el techo ni los pisos de arriba.
  4. Renderiza ~10 veces por segundo (cámara apagada y encendida por intervalo), no cada frame.
  5. RawImage dentro de `ZonaMapa`.
- **Además:** kit común, contrato del Día 1, unir las piezas y el PR del grupo, y los PR de los grupos 1 y 2.
- **Terminado cuando:** al subir de piso el mapa cambia a la planta nueva sola y medimos los FPS con y sin minimapa.

---

## Qué se pasan

| De | A | Qué | Cuándo |
|---|---|---|---|
| Christian | Todos | Revisar juntos el contrato que ya está en el repo | Día 1, mañana |
| Integrante 3 | Integrantes 2 y 4 | `HUDMinimapa` con `ZonaMapa` y `ZonaBarra` (aunque sea vacío) | Día 1 |
| Integrante 1 | Integrantes 2, 3 y 4 | `FloorTracker` con eventos | Día 1–2 |
| Integrante 2 | Christian | `FloorUI` | Día 2 |
| Integrante 3 | Christian | Flecha + visibilidad + prueba en Quest | Día 2–3 |
| Christian | develop | PR del grupo + video | Fin del Día 2 |

## Pendientes y decisiones abiertas

- [ ] ¿Mapa fijo (planta completa) o que siga al usuario con zoom? Propuesta: **planta completa con norte fijo** para el avance; seguir al usuario queda como mejora.
- [ ] ¿HUD pegado a la vista o en la muñeca izquierda? Propuesta: a la vista para el avance, probar la muñeca en las gafas si hay tiempo.
- [ ] ¿Se muestra también en Modo Dron? Propuesta: no (el objetivo dice Peatón).
- [ ] Medir el costo real en la Quest (FPS con y sin minimapa).

## Sugerencias

- El **Integrante 1 es el cuello de botella**: que suba una versión simple (sin histéresis) el Día 1 y la mejore después.
- Usen el **edificio de 4 pisos** para probar el corte del techo: si se ve la cubierta marrón, el `farClipPlane` está mal.
- Muestren en la demo la **tecla N** (salto de piso) y también **subir la escalera caminando**: las dos deben actualizar barra y mapa.

## Qué presentan (5–7 min)

1. **Enfoque (1 min):** contrato `FloorTracker` → `FloorUI` + `Minimapa`, reutilizando `NivelesEdificio` del visor.
2. **Demo (2–3 min):** casa de 2 pisos: caminar, girar, subir; la barra y el mapa cambian. Luego el edificio de 4 pisos sin tocar código.
3. **Ligereza (1 min):** Render Texture de 256x256 a ~10 por segundo, cálculo de piso cada 0.1 s, FPS medidos.
4. **Reparto (30 s).**
5. **Dificultades y siguiente paso (1 min):** entrepisos, HUD en la muñeca, mapa con zoom.
