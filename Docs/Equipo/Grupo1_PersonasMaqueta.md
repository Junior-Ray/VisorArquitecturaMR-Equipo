# Grupo 1 – Personas estáticas en Modo Maqueta (5 integrantes)

**Coordinador:** Integrante 5 · **Rama:** `feature/personas-maqueta` · **Carpeta:** `Assets/Features/PersonasMaqueta/`

## Objetivo

Al cargar **cualquier .glb**, aparecen personas low-poly apoyadas en sus pisos. Solo se ven en **Modo Maqueta** (tecla M o botón X) y giran, se escalan y se mueven junto con la maqueta. Personas **estáticas**; animación solo como plus.

## Cómo funciona el visor (lo que necesitan saber)

- Cuando llega `VisorEventos.OnModeloListo`, el edificio está a escala 1:1, con su base en Y = 0 y **con colliders**. Es el único momento en que los raycasts funcionan.
- Al entrar a Maqueta, el visor escala `ContenedorModelo` a 0.03 y **apaga todos los colliders** del edificio. Al salir, **los vuelve a encender todos**, incluidos los de los hijos. Por eso las personas no llevan collider.
- Si las personas son hijas de `ContenedorModelo`, se escalan, giran y mueven solas con la maqueta, y se destruyen solas al cargar otro .glb.
- `NivelesEdificio` trae la altura de cada piso (ordenados de abajo hacia arriba).

## Antes de empezar (todos)

- [ ] Unity 6000.3.26f1, Git + Git LFS (`git lfs install`), VS Code con la extensión Unity.
- [ ] Clonar el **repositorio del equipo** (no el original), cambiar a `feature/personas-maqueta`, abrir la escena `Assets/_Recovery/0 (1).unity`.
- [ ] Dar Play y presionar **1** (los 2 .glb de prueba ya vienen en `Assets/StreamingAssets/`) y luego **M**.

---

## Contrato (ya está en `Assets/Features/PersonasMaqueta/`)

Los archivos ya existen en la carpeta del grupo con funciones vacías y comentarios `TODO`; compilan desde el primer momento. Este bloque es solo un resumen: **no cambien nombres ni parámetros sin avisar al coordinador.**

```csharp
// PuntoPersona.cs  (Integrante 2)
public struct PuntoPersona
{
    public Vector3 posicion;   // mundo, escala 1:1, sobre la losa
    public int piso;           // índice en NivelesEdificio (0 = planta baja)
}

// BuscadorPuntosPersonas.cs  (Integrante 2)
public static class BuscadorPuntosPersonas
{
    public static List<PuntoPersona> Buscar(Bounds limites, IReadOnlyList<Vector3> niveles,
                                            int maximo, int semilla) { return new List<PuntoPersona>(); }
}

// CatalogoPersonas.cs  (Integrante 1) – ScriptableObject en Resources/PersonasMaqueta/CatalogoPersonas.asset
[CreateAssetMenu(menuName = "Visor/Catalogo Personas")]
public class CatalogoPersonas : ScriptableObject
{
    public GameObject[] prefabs;
}

// GeneradorPersonas.cs  (Integrante 3)
public static class GeneradorPersonas
{
    // Crea un hijo "PersonasMaqueta" bajo el contenedor, instancia y devuelve esa raíz.
    public static Transform Generar(Transform contenedor, List<PuntoPersona> puntos,
                                    GameObject[] prefabs, int semilla) { return null; }
}

// PersonasMaqueta.cs  (Integrante 4) – punto de entrada, se crea solo
public class PersonasMaqueta : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear() => new GameObject("PersonasMaqueta").AddComponent<PersonasMaqueta>();
    // OnEnable: VisorEventos.OnModeloListo += Generar; VisorEventos.OnModoCambiado += CambiarVisibilidad;
}
```

---

## Tareas por integrante

### Integrante 1 – Catálogo de personas

- **Hace:** 4 a 6 prefabs (de pie, sentada, caminando en pose fija, conversando). Fuentes CC0: Kenney, Quaternius. Alternativa muy ligera: siluetas 2D en PNG sobre un Quad (típicas en maquetas de arquitectura).
- **Reglas:** altura real de 1.70 m, pivote en los pies, máximo ~2 000 triángulos, 1 material URP/Lit, sin collider, sin sombras.
- **Recibe:** nada (puede empezar ya).
- **Entrega a:** Integrante 3 → `CatalogoPersonas.asset` con los prefabs en `Resources/PersonasMaqueta/`.
- **Terminado cuando:** los prefabs se ven bien a escala 1:1 junto al edificio de prueba y se anota su número de triángulos.

### Integrante 2 – Puntos válidos sobre los pisos

- **Hace:** `BuscadorPuntosPersonas.Buscar()`:
  1. Rejilla de puntos sobre `limites` (por ejemplo cada 1.5 m).
  2. `Physics.RaycastAll` hacia abajo desde encima del edificio.
  3. Acepta golpes con `normal.y > 0.7`.
  4. Exige espacio libre: `Physics.CheckCapsule` de 0.25 m de radio y 1.8 m de alto, un poco por encima del piso.
  5. Evita el techo exterior: solo alturas cercanas a algún valor de `niveles`.
  6. Mezcla con la `semilla` y devuelve hasta `maximo` puntos, repartidos entre pisos.
- **Recibe:** `LimitesModelo` y `NivelesEdificio` del kit común.
- **Entrega a:** Integrante 3 → la lista de `PuntoPersona`.
- **Terminado cuando:** con `Gizmos` o esferitas de prueba se ven puntos sobre los 2 y 4 pisos, ninguno dentro de muros ni en el techo.

### Integrante 3 – Generación

- **Hace:** `GeneradorPersonas.Generar()`: crea el hijo `PersonasMaqueta` bajo el contenedor, instancia un prefab al azar en cada punto, rotación al azar en Y, quita cualquier collider que traiga el prefab.
- **Recibe:** puntos (Integrante 2) y prefabs (Integrante 1). Mientras tanto prueba con cubos de 1.70 m y puntos inventados.
- **Entrega a:** Integrante 4 → la raíz `PersonasMaqueta` para mostrar u ocultar.
- **Terminado cuando:** la misma semilla da siempre el mismo resultado y no quedan personas flotando.

### Integrante 4 – Ciclo de vida y rendimiento

- **Hace:** `PersonasMaqueta.cs`: se crea solo; al recibir `OnModeloListo` llama a Buscar y Generar y deja todo oculto; con `OnModoCambiado` muestra solo si el modo es `Maqueta`. Tecla **P** (solo Editor) para regenerar con otra semilla.
- **Mide:** ventana **Stats** del Game view: triángulos y batches con y sin personas.
- **Recibe:** las funciones de los integrantes 2 y 3 (usa las vacías del contrato mientras tanto).
- **Entrega a:** Coordinador → módulo completo + tabla de rendimiento.
- **Terminado cuando:** M muestra las personas, M otra vez (o V) las oculta, cargar otro .glb no deja personas viejas.

### Integrante 5 (Coordinador) – Integración, pruebas y plus

- **Hace:** revisa el contrato con el grupo el Día 1, une las piezas, prueba con los 2 .glb de prueba y al menos 1 real, prepara la demo y abre el PR a `develop`.
- **Plus (solo si todo lo anterior funciona):** un `Animator` con un clip idle en 1 o 2 personas, con *Culling Mode* = *Cull Completely*.
- **Entrega a:** Christian → PR + video de 30 s.

---

## Qué se pasan

| De | A | Qué | Cuándo |
|---|---|---|---|
| Coordinador | Todos | Revisar juntos el contrato que ya está en el repo | Día 1, mañana |
| Integrante 1 | Integrante 3 | `CatalogoPersonas.asset` + prefabs | Día 1 |
| Integrante 2 | Integrante 3 | `Buscar()` funcionando | Día 1–2 |
| Integrante 3 | Integrante 4 | `Generar()` funcionando | Día 2 |
| Integrante 4 | Coordinador | Módulo completo + medidas | Día 2 |
| Coordinador | Christian | PR a `develop` + video | Fin del Día 2 |

## Pendientes y decisiones abiertas

- [ ] ¿Cuántas personas por edificio? Propuesta: 1 cada 15 m² de piso, máximo 30.
- [ ] ¿Personas también en el exterior (terreno)? Propuesta: sí, si el punto está sobre el nivel de planta baja.
- [ ] ¿Siluetas 2D o modelos 3D? Elegir el Día 1 según lo que consiga el Integrante 1.
- [ ] Confirmar con octavo que solo deben verse en Modo Maqueta (no en Dron).

## Sugerencias

- Empiecen con **cubos de 1.70 m** en vez de personas: si los cubos quedan bien puestos, cambiar a personas es trivial.
- Prueben primero el edificio de **4 pisos**: ahí se ven los errores de techo y de pisos superiores.
- Usen siempre la **misma semilla** en la demo para que salga igual que en el ensayo.

## Qué presentan (5–7 min)

1. **Enfoque (1 min):** cómo ubican personas en cualquier .glb (raycasts + `NivelesEdificio`) sin configurar nada.
2. **Demo (2–3 min):** casa de 2 pisos → M → personas → girar y escalar; luego el edificio de 4 pisos sin tocar código.
3. **Ligereza (1 min):** triángulos por figura, total en escena, sin colliders ni sombras.
4. **Reparto (30 s):** qué hizo cada uno.
5. **Dificultades y siguiente paso (1 min).**
