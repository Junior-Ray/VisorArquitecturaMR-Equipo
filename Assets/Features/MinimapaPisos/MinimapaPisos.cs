// GRUPO 3 – Integrante 5 (coordinador general): punto de entrada del módulo
// ------------------------------------------------------------------------------------------------
// Se crea solo al dar Play y agrega las 5 piezas del grupo en este orden:
//   FloorTracker (Int. 1) → HUDMinimapa (Int. 3) → MinimapaCamara (Int. 5) → FloorUI (Int. 2) → MarcadorJugador (Int. 4)
// Cada integrante solo edita SU archivo.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class MinimapaPisos : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        if (FindFirstObjectByType<MinimapaPisos>() != null) return;
        GameObject go = new GameObject("Modulo_MinimapaPisos");
        go.AddComponent<MinimapaPisos>();
        go.AddComponent<FloorTracker>();
        go.AddComponent<HUDMinimapa>();
        go.AddComponent<MinimapaCamara>();
        go.AddComponent<FloorUI>();
        go.AddComponent<MarcadorJugador>();
    }
}
