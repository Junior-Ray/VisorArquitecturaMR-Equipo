// GRUPO 3 – Integrante 4: Flecha del usuario sobre el minimapa
// ------------------------------------------------------------------------------------------------
// Pasos sugeridos:
//   1. Cuando HUDMinimapa.Instancia.ZonaMapa exista, crear una Image con forma de flecha como hija.
//   2. Cada frame (es barato): anchoredPosition según FloorTracker.PosicionNormalizada
//      (0..1 → de la esquina inferior izquierda a la superior derecha de ZonaMapa).
//   3. Rotación en Z = -FloorTracker.Yaw (el mapa tiene el norte fijo).
// Sin capas nuevas (no se toca el TagManager). Además: responsable de las pruebas en la Quest.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class MarcadorJugador : MonoBehaviour
{
    private RectTransform flecha;

    void Update()
    {
        // TODO (Integrante 4): crear la flecha si aún no existe y actualizar posición y giro.
    }
}
