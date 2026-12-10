// GRUPO 1 – Integrante 4: Ciclo de vida (punto de entrada del módulo)
// ------------------------------------------------------------------------------------------------
// Se crea solo al dar Play (no se arrastra a la escena).
//  - OnModeloListo  → busca los puntos válidos UNA sola vez (modelo a 1:1 y con colliders),
//                     los guarda en coordenadas locales del contenedor, elige y genera personas OCULTAS.
//  - OnModoCambiado → las muestra solo en Modo Maqueta.
//  - Tecla P (solo Editor) → regenera con otra semilla usando los puntos guardados: no lanza rayos,
//    así que también funciona en Modo Maqueta (edificio escalado y sin colliders).
//  - Al cargar otro .glb el contenedor se destruye y las personas con él.
// Nada se ejecuta por frame en las gafas: Update solo existe en el Editor.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public class PersonasMaqueta : MonoBehaviour
{
    [Tooltip("Máximo de personas por edificio.")]
    public int maximoPersonas = 30;

    [Tooltip("Misma semilla = mismo resultado en cada demo.")]
    public int semilla = 12345;

    private Transform raizPersonas;
    private Transform contenedorActual;
    private CatalogoPersonas catalogo;

    // Puntos válidos del modelo actual, en coordenadas LOCALES del contenedor (escala 1:1).
    private readonly List<PuntoPersona> candidatosLocales = new List<PuntoPersona>();
    private float pasoRejilla;
    private int semillaActual;

    // Si el modelo llega estando en Maqueta (colliders apagados), la búsqueda espera a salir de ella.
    private Transform contenedorPendiente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        if (FindFirstObjectByType<PersonasMaqueta>() != null) return;
        new GameObject("Modulo_PersonasMaqueta").AddComponent<PersonasMaqueta>();
    }

    void OnEnable()
    {
        VisorEventos.OnModeloListo += AlCargarModelo;
        VisorEventos.OnModoCambiado += AlCambiarModo;
    }

    void OnDisable()
    {
        VisorEventos.OnModeloListo -= AlCargarModelo;
        VisorEventos.OnModoCambiado -= AlCambiarModo;
    }

#if UNITY_EDITOR
    void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null || !teclado.pKey.wasPressedThisFrame) return;
        if (contenedorActual == null || candidatosLocales.Count == 0) return; // sin modelo o modelo ya destruido

        semillaActual++;
        GenerarDesdeCandidatos(true);
    }
#endif

    private void AlCargarModelo(Transform contenedor)
    {
        // Referencias del modelo anterior (su contenedor ya fue destruido por el visor).
        DestruirPersonas();
        candidatosLocales.Clear();
        contenedorActual = null;
        contenedorPendiente = null;

        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || contenedor == null) return;

        if (visor.ModoActual == ModoVisor.Maqueta)
        {
            contenedorPendiente = contenedor;
            return;
        }

        if (catalogo == null) catalogo = Resources.Load<CatalogoPersonas>(CatalogoPersonas.RutaResources);
        if (catalogo == null || catalogo.prefabs == null || catalogo.prefabs.Length == 0)
        {
            Debug.LogWarning("[G1 Personas] Falta el asset Resources/" + CatalogoPersonas.RutaResources + " con prefabs.");
            return;
        }

        Stopwatch reloj = Stopwatch.StartNew();
        List<PuntoPersona> candidatos = BuscadorPuntosPersonas.BuscarCandidatos(
            visor.LimitesModelo, visor.NivelesEdificio, contenedor, out pasoRejilla);

        // Locales al contenedor: siguen siendo válidos aunque luego se escale/gire/mueva la maqueta.
        foreach (PuntoPersona p in candidatos)
            candidatosLocales.Add(new PuntoPersona { posicion = contenedor.InverseTransformPoint(p.posicion), piso = p.piso });

        contenedorActual = contenedor;
        semillaActual = semilla;
        GenerarDesdeCandidatos(false, reloj);
    }

    /// <summary>Elige puntos con la semilla actual y crea las personas bajo el contenedor actual.</summary>
    private void GenerarDesdeCandidatos(bool avisarEnVisor, Stopwatch reloj = null)
    {
        if (reloj == null) reloj = Stopwatch.StartNew();
        DestruirPersonas();

        // La elección trabaja a escala 1:1 (coordenadas locales); luego se pasa a mundo para Generar().
        List<PuntoPersona> elegidos = BuscadorPuntosPersonas.Elegir(candidatosLocales, pasoRejilla, maximoPersonas, semillaActual);
        for (int i = 0; i < elegidos.Count; i++)
        {
            PuntoPersona p = elegidos[i];
            p.posicion = contenedorActual.TransformPoint(p.posicion);
            elegidos[i] = p;
        }

        raizPersonas = GeneradorPersonas.Generar(contenedorActual, elegidos, catalogo.prefabs, semillaActual);
        reloj.Stop();

        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (raizPersonas != null) raizPersonas.gameObject.SetActive(visor != null && visor.ModoActual == ModoVisor.Maqueta);

        Medir(out int triangulos, out int materiales);
        int pisos = visor != null ? visor.NivelesEdificio.Count : 0;
        string resumen = $"{elegidos.Count} personas · {pisos} pisos · {triangulos} triángulos · {materiales} materiales · {reloj.Elapsed.TotalMilliseconds:0.0} ms (semilla {semillaActual})";
        Debug.Log("[G1 Personas] " + resumen);
        if (avisarEnVisor && visor != null) visor.MostrarMensaje("Personas: " + resumen);
    }

    private void Medir(out int triangulos, out int materiales)
    {
        triangulos = 0;
        materiales = 0;
        if (raizPersonas == null) return;

        var distintos = new HashSet<Material>();
        foreach (MeshFilter mf in raizPersonas.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh m = mf.sharedMesh;
            if (m == null) continue;
            for (int s = 0; s < m.subMeshCount; s++) triangulos += (int)(m.GetIndexCount(s) / 3);
        }
        foreach (Renderer r in raizPersonas.GetComponentsInChildren<Renderer>(true))
            foreach (Material mat in r.sharedMaterials)
                if (mat != null) distintos.Add(mat);
        materiales = distintos.Count;
    }

    private void DestruirPersonas()
    {
        if (raizPersonas != null) Destroy(raizPersonas.gameObject);
        raizPersonas = null;
    }

    private void AlCambiarModo(ModoVisor modo)
    {
        if (contenedorPendiente != null && modo != ModoVisor.Maqueta)
        {
            AlCargarModelo(contenedorPendiente);
            return;
        }
        if (raizPersonas != null) raizPersonas.gameObject.SetActive(modo == ModoVisor.Maqueta);
    }
}
