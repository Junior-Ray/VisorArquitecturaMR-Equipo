# Grupo 2 – Objetos por texto o voz (4 integrantes)

**Coordinador:** Integrante 4 · **Rama:** `feature/objetos-dinamicos` · **Carpeta:** `Assets/Features/ObjetosDinamicos/`

## Objetivo

El usuario escribe o dice «colocar silla», «poner mesa», «eliminar último» y el objeto aparece **apoyado en el piso** del .glb cargado, en tiempo real. **Texto es obligatorio; voz es la segunda capa.**

Flujo: **Texto o voz → Intérprete → Catálogo → Colocador → objeto hijo de `ContenedorModelo`**. La voz solo produce texto y entra por el mismo intérprete.

## Cómo funciona el visor (lo que necesitan saber)

- Se coloca en **Modo Peatón o Dron**. En Maqueta el visor apaga los colliders del edificio y el raycast no encuentra piso.
- `RayoPuntero` da el rayo del mando derecho (o del mouse en el Editor). Alternativa: un punto 2 m frente a `CamaraPrincipal`, bajado al piso con un raycast.
- Los objetos van en un hijo `ObjetosAgregados` de `ContenedorModelo`: así aparecen también en la maqueta y se borran solos al cargar otro .glb.
- `MostrarMensaje("Silla colocada")` reutiliza la barra de estado del menú.
- **Cuidado:** en el Editor el visor usa W A S D E Q C Espacio **M** V N TAB. Si escriben «mesa» en un campo de texto, la M activa la maqueta. Para la demo usen botones rápidos o pidan a Christian el bloqueo de atajos.
- Un Canvas en *Screen Space* **no se ve en las gafas**: el panel va en *World Space*.

## Antes de empezar (todos)

- [ ] Unity 6000.3.26f1, Git + Git LFS, VS Code con la extensión Unity.
- [ ] Clonar el **repositorio del equipo** (no el original), cambiar a `feature/objetos-dinamicos`, abrir `Assets/_Recovery/0 (1).unity`.
- [ ] Play y tecla **1** (los .glb de prueba ya vienen en `Assets/StreamingAssets/`).

---

## Contrato (ya está en `Assets/Features/ObjetosDinamicos/`)

Los archivos ya existen en la carpeta del grupo con funciones vacías y comentarios `TODO`; compilan desde el primer momento. Este bloque es solo un resumen: **no cambien nombres ni parámetros sin avisar al coordinador.**

```csharp
// CatalogoObjetos.cs  (Integrante 1) – en Resources/ObjetosDinamicos/CatalogoObjetos.asset
[System.Serializable]
public class EntradaObjeto
{
    public string id;            // "silla"
    public string[] sinonimos;   // "sillas", "asiento"
    public GameObject prefab;
}

[CreateAssetMenu(menuName = "Visor/Catalogo Objetos")]
public class CatalogoObjetos : ScriptableObject
{
    public List<EntradaObjeto> entradas = new List<EntradaObjeto>();
    public EntradaObjeto Buscar(string palabra) { ... }   // por id o sinónimo (Int. 1 completa)
    public EntradaObjeto BuscarPorId(string id) { ... }   // ya hecho
}

// InterpreteComandos.cs  (Integrante 2)
public enum AccionComando { Desconocido, Colocar, EliminarUltimo, EliminarTodo, Rotar }

public struct Comando
{
    public AccionComando accion;
    public string idObjeto;      // vacío si no aplica
    public string textoOriginal;
}

public static class InterpreteComandos
{
    public static Comando Interpretar(string texto, CatalogoObjetos catalogo) { return default; }
}

// ColocadorObjetos.cs  (Integrante 3) – ya trae ObtenerRaiz() que crea ContenedorModelo/ObjetosAgregados
public class ColocadorObjetos : MonoBehaviour
{
    public bool Colocar(EntradaObjeto entrada) { return false; }
    public void EliminarUltimo() { }
    public void EliminarTodo() { }
    public void RotarUltimo(float grados) { }
}

// ObjetosDinamicos.cs  (Integrante 4) – punto de entrada, se crea solo
public class ObjetosDinamicos : MonoBehaviour
{
    public static ObjetosDinamicos Instancia { get; private set; }
    // La UI y la voz llaman SOLO a esto (ya conectado al intérprete y al colocador):
    public void EjecutarTexto(string texto) { ... }
}
```

---

## Tareas por integrante

### Integrante 1 – Catálogo y diccionario

- **Hace:** 6 a 8 prefabs low-poly a escala real (silla, mesa, sofá, cama, planta, lámpara, banca, estante). Fuente CC0: Kenney Furniture Kit.
- **Reglas:** pivote en la base, máximo ~1 500 triángulos, 1 material URP/Lit, un `BoxCollider` simple (no MeshCollider).
- **Llena** `CatalogoObjetos.asset` con id y sinónimos (singular, plural, variantes: «banca», «banco», «asiento»).
- **Recibe:** nada (puede empezar ya).
- **Entrega a:** Integrantes 2 y 3 → el `.asset` con prefabs.
- **Terminado cuando:** cada objeto se ve proporcionado junto al edificio de prueba y su tabla de triángulos está anotada.

### Integrante 2 – Intérprete + voz

- **Hace:** `InterpreteComandos.Interpretar()`:
  1. Minúsculas, sin tildes, sin signos.
  2. Quita artículos y relleno: «un», «una», «el», «la», «por favor».
  3. Verbo → acción: colocar/poner/agregar/añadir → `Colocar`; eliminar/borrar/quitar + «último» → `EliminarUltimo`; + «todo» → `EliminarTodo`; girar/rotar → `Rotar`.
  4. Busca el objeto con `catalogo.Buscar()`, probando también sin la «s» final.
- **Prueba:** una lista de 20 frases con su resultado esperado (puede ser un test en el Test Runner o un script con `Debug.Log`).
- **Luego, voz:** `VozEditor.cs` con `UnityEngine.Windows.Speech.DictationRecognizer` (solo Windows; activar reconocimiento de voz en línea en Privacidad de Windows). Al reconocer una frase, llama a `ObjetosDinamicos.Instancia.EjecutarTexto(frase)`. Tecla **K** para empezar o detener la escucha.
- **Recibe:** catálogo del Integrante 1 (mientras tanto, uno de prueba con cubos).
- **Entrega a:** Integrante 4 → intérprete probado + `VozEditor.cs`.
- **Terminado cuando:** las 20 frases dan el resultado esperado y la voz en el Editor coloca al menos 3 objetos distintos.

### Integrante 3 – Colocación en la escena

- **Hace:** `ColocadorObjetos`:
  1. Raycast con `RayoPuntero`; si no toca piso, punto 2 m frente a la cámara bajado al piso.
  2. Acepta solo superficies con `normal.y > 0.7`.
  3. Apoya el objeto por su base y lo orienta hacia el usuario.
  4. Lo crea como hijo de `ContenedorModelo/ObjetosAgregados`.
  5. Guarda una pila para «eliminar último»; «eliminar todo» vacía la pila; «rotar» gira 90° el último.
  6. Si el modo es `Maqueta` o no hay modelo, no coloca y avisa con `MostrarMensaje`.
- **Recibe:** prefabs del Integrante 1 (mientras tanto, cubos).
- **Entrega a:** Integrante 4.
- **Terminado cuando:** en los 2 .glb el objeto queda apoyado, no flota ni se hunde, y en ambos pisos.

### Integrante 4 (Coordinador) – UI + integración

- **Hace:** `ObjetosDinamicos.cs` (se crea solo, une intérprete y colocador en `EjecutarTexto`).
- **Panel World Space** a la **derecha** del usuario (la izquierda es del minimapa de G3): botones rápidos «Silla», «Mesa», «Planta», «Sofá», «Deshacer», «Borrar todo», un texto de respuesta y, solo en el Editor, un campo de texto. Tecla **O** para mostrar u ocultar el panel.
- **Opcional:** sample **Spatial Keyboard** del XR Interaction Toolkit para escribir en las gafas.
- **Recibe:** piezas de los integrantes 1, 2 y 3.
- **Entrega a:** Christian → PR a `develop` + video de 30 s.
- **Terminado cuando:** los botones y el texto colocan objetos en los 2 .glb y el panel se ve en el Game view en modo VR.

---

## Qué se pasan

| De | A | Qué | Cuándo |
|---|---|---|---|
| Coordinador | Todos | Revisar juntos el contrato que ya está en el repo | Día 1, mañana |
| Integrante 1 | Integrantes 2 y 3 | `CatalogoObjetos.asset` + prefabs | Día 1 |
| Integrante 2 | Integrante 4 | Intérprete probado | Día 1–2 |
| Integrante 3 | Integrante 4 | Colocador funcionando | Día 2 |
| Integrante 2 | Integrante 4 | `VozEditor.cs` | Día 2 (si llega) |
| Coordinador | Christian | PR + video | Fin del Día 2 |
| Coordinador | Christian | Pedido del bloqueo de atajos (si lo necesitan) | Día 1 |

## Pendientes y decisiones abiertas

- [ ] Lista final de objetos (máximo 8 para el avance).
- [ ] ¿Se colocan donde apunta el mando o frente al usuario? Propuesta: donde apunta, y si no toca piso, frente al usuario.
- [ ] ¿Los objetos colocados bloquean el paso? Propuesta: sí (BoxCollider), es más realista.
- [ ] Voz en las gafas: queda como **siguiente paso** con el [Meta Voice SDK](https://developers.meta.com/horizon/documentation/unity/voice-sdk-overview/), que usa Wit.ai (cuenta, token, internet; el español está en vista previa). No es entregable del avance.

## Sugerencias

- Hagan funcionar **un solo objeto** de punta a punta (botón «Silla» → silla en el piso) antes de ampliar el catálogo.
- El intérprete se prueba **sin Unity abierto en Play**: es puro texto, ideal para avanzar en paralelo.
- En la demo usen los **botones rápidos**; dejen el campo de texto y la voz como segunda parte.

## Qué presentan (5–7 min)

1. **Enfoque (1 min):** flujo Texto/Voz → Intérprete → Catálogo → Colocación, igual para cualquier .glb.
2. **Demo (2–3 min):** botones y texto en la casa de 2 pisos, «eliminar último», luego el edificio de 4 pisos; voz en el Editor si funciona.
3. **Ligereza (1 min):** triángulos por objeto, colliders simples, nada calculado cada frame.
4. **Reparto (30 s).**
5. **Dificultades y siguiente paso (1 min):** voz en Quest con Voice SDK, teclado en VR.
