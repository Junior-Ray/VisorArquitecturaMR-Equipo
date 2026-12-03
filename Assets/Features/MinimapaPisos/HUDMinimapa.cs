// GRUPO 3 – Integrante 3: HUD VR, flecha del usuario y visibilidad
// ------------------------------------------------------------------------------------------------
// CONTRATO: entregar ZonaMapa y ZonaBarra (el Día 1, aunque sean cajas vacías).
//
// Pasos sugeridos:
//   1. Canvas en World Space, hijo de VisorArquitecturaManager.Instancia.CamaraPrincipal,
//      abajo a la izquierda (ej. posición local (-0.16, -0.12, 0.45), escala 0.0005; ajustar probando).
//      Ejemplo de referencia en el visor: InicializarVinetaConfort() en VisorArquitecturaManager.Locomotion.cs.
//   2. Fondo + marco + ZonaMapa (cuadrada) + ZonaBarra (vertical, al lado).
//   3. Flecha del usuario (Image) dentro de ZonaMapa, movida con FloorTracker.PosicionNormalizada
//      y girada con FloorTracker.Yaw. Sin capas nuevas.
//   4. Visible solo en Modo Peatón (VisorEventos.OnModoCambiado).
// Screen Space NO se ve en las gafas.
// ------------------------------------------------------------------------------------------------
using UnityEngine;

public class HUDMinimapa : MonoBehaviour
{
    public static HUDMinimapa Instancia { get; private set; }

    /// <summary>Aquí van el RawImage del minimapa (Int. 4) y la flecha (Int. 3).</summary>
    public RectTransform ZonaMapa { get; private set; }

    /// <summary>Aquí van los segmentos de pisos (Int. 2).</summary>
    public RectTransform ZonaBarra { get; private set; }

    void Awake()
    {
        Instancia = this;
    }

    void OnEnable() { VisorEventos.OnModoCambiado += AlCambiarModo; }
    void OnDisable() { VisorEventos.OnModoCambiado -= AlCambiarModo; }

    void Start()
    {
        // TODO (Integrante 3): construir el Canvas World Space y asignar ZonaMapa y ZonaBarra.
    }

    private void AlCambiarModo(ModoVisor modo)
    {
        // TODO (Integrante 3): mostrar el HUD solo si modo == ModoVisor.Peaton.
    }
}
