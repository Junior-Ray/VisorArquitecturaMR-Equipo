// GRUPO 3 – Integrante 5 (coordinador general): Minimapa
// ------------------------------------------------------------------------------------------------
// Pasos sugeridos:
//   1. Cámara ortográfica mirando hacia abajo → RenderTexture 256x256. Sin AudioListener,
//      sin sombras ni postproceso.
//   2. orthographicSize según el lado mayor de LimitesModelo (planta completa, norte fijo).
//   3. Altura = FloorTracker.AlturaPisoActual + 2.4 m; nearClipPlane 0.05; farClipPlane ~2.6 m
//      (así no se ven el techo ni los pisos de arriba).
//   4. Renderizar ~10 veces por segundo, no cada frame.
//   5. RawImage dentro de HUDMinimapa.Instancia.ZonaMapa.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class MinimapaCamara : MonoBehaviour
{
    public RenderTexture Textura { get; private set; }

    [Tooltip("Resolución de la Render Texture (cuadrada).")]
    public int resolucion = 256;

    [Tooltip("Veces por segundo que se redibuja el minimapa.")]
    public float refrescosPorSegundo = 10f;

    void OnEnable()
    {
        VisorEventos.OnModeloListo += AlCargarModelo;
        FloorTracker.OnPisoCambiado += AlCambiarPiso;
    }

    void OnDisable()
    {
        VisorEventos.OnModeloListo -= AlCargarModelo;
        FloorTracker.OnPisoCambiado -= AlCambiarPiso;
    }

    private void AlCargarModelo(Transform contenedor)
    {
        // TODO (Integrante 5): crear/ajustar la cámara y la RenderTexture al tamaño del modelo.
    }

    private void AlCambiarPiso(int piso)
    {
        // TODO (Integrante 5): mover la cámara a la altura del piso nuevo.
    }

    void OnDestroy()
    {
        if (Textura != null) Textura.Release();
    }
}
