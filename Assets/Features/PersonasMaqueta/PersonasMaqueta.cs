// GRUPO 1 – Integrante 4: Ciclo de vida (punto de entrada del módulo)
// ------------------------------------------------------------------------------------------------
// Se crea solo al dar Play (no se arrastra a la escena).
//  - OnModeloListo  → busca puntos, genera personas y las deja OCULTAS.
//  - OnModoCambiado → las muestra solo en Modo Maqueta.
//  - Al cargar otro .glb el contenedor se destruye y las personas con él.
// TODO (Integrante 4): tecla P (solo Editor) para regenerar con otra semilla, medir rendimiento.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class PersonasMaqueta : MonoBehaviour
{
    [Tooltip("Máximo de personas por edificio.")]
    public int maximoPersonas = 30;

    [Tooltip("Misma semilla = mismo resultado en cada demo.")]
    public int semilla = 12345;

    private Transform raizPersonas;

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

    private void AlCargarModelo(Transform contenedor)
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || contenedor == null) return;

        CatalogoPersonas catalogo = Resources.Load<CatalogoPersonas>(CatalogoPersonas.RutaResources);
        if (catalogo == null || catalogo.prefabs == null || catalogo.prefabs.Length == 0)
        {
            Debug.LogWarning("[G1 Personas] Falta el asset Resources/" + CatalogoPersonas.RutaResources + " con prefabs.");
            return;
        }

        var puntos = BuscadorPuntosPersonas.Buscar(visor.LimitesModelo, visor.NivelesEdificio, maximoPersonas, semilla);
        raizPersonas = GeneradorPersonas.Generar(contenedor, puntos, catalogo.prefabs, semilla);

        if (raizPersonas != null) raizPersonas.gameObject.SetActive(visor.ModoActual == ModoVisor.Maqueta);
        Debug.Log("[G1 Personas] Puntos encontrados: " + puntos.Count);
    }

    private void AlCambiarModo(ModoVisor modo)
    {
        if (raizPersonas != null) raizPersonas.gameObject.SetActive(modo == ModoVisor.Maqueta);
    }
}
