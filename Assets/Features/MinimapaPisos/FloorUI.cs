// GRUPO 3 – Integrante 2: Barra dinámica de pisos
// ------------------------------------------------------------------------------------------------
// CONTRATO: Construir(total) crea N segmentos por código dentro de HUDMinimapa.Instancia.ZonaBarra;
//           Resaltar(piso) marca el actual. Escucha los eventos de FloorTracker.
// Mientras ZonaBarra sea null, prueben con un Canvas propio y un botón que simule 2, 3 o 5 pisos.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class FloorUI : MonoBehaviour
{
    void OnEnable()
    {
        FloorTracker.OnPisosDetectados += Construir;
        FloorTracker.OnPisoCambiado += Resaltar;
    }

    void OnDisable()
    {
        FloorTracker.OnPisosDetectados -= Construir;
        FloorTracker.OnPisoCambiado -= Resaltar;
    }

    /// <summary>Borra los segmentos anteriores y crea uno por piso, de abajo hacia arriba, con su número.</summary>
    public void Construir(int totalPisos)
    {
        // TODO (Integrante 2)
    }

    /// <summary>Resalta el segmento del piso indicado (0 = planta baja).</summary>
    public void Resaltar(int piso)
    {
        // TODO (Integrante 2)
    }
}
