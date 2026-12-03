// ================================================================================================
// EVENTOS COMUNES DEL VISOR (lo usan los 3 grupos)
// ------------------------------------------------------------------------------------------------
// Vigila el estado del VisorArquitecturaManager y avisa con eventos cuando:
//   - termina de cargarse un .glb  -> OnModeloListo(contenedor)
//   - cambia el modo               -> OnModoCambiado(modo)
// Se crea solo al dar Play: NO hay que arrastrarlo a la escena.
//
// Uso en cualquier script:
//   void OnEnable()  { VisorEventos.OnModeloListo += AlCargarModelo; }
//   void OnDisable() { VisorEventos.OnModeloListo -= AlCargarModelo; }
// ================================================================================================

using System;
using UnityEngine;

public class VisorEventos : MonoBehaviour
{
    /// <summary>Un .glb terminó de cargarse. Ya existen NivelesEdificio y LimitesModelo.</summary>
    public static event Action<Transform> OnModeloListo;

    /// <summary>El usuario cambió de modo (Peatón, Dron, Maqueta) o se descargó el modelo.</summary>
    public static event Action<ModoVisor> OnModoCambiado;

    /// <summary>Último modo conocido.</summary>
    public static ModoVisor ModoActual { get; private set; } = ModoVisor.SinModelo;

    private VisorArquitecturaManager visor;
    private Transform ultimoContenedor;
    private bool ultimoCargado;

    // Limpia los eventos si el Editor tiene desactivado "Reload Domain" al dar Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        OnModeloListo = null;
        OnModoCambiado = null;
        ModoActual = ModoVisor.SinModelo;
    }

    // Se crea automáticamente después de cargar la escena.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        if (FindFirstObjectByType<VisorEventos>() != null) return;
        new GameObject("VisorEventos").AddComponent<VisorEventos>();
    }

    void Update()
    {
        if (visor == null)
        {
            visor = VisorArquitecturaManager.Instancia;
            if (visor == null) return;
        }

        // 1. ¿Terminó de cargarse un modelo nuevo?
        bool cargado = visor.ModeloCargado;
        Transform contenedor = visor.ContenedorModelo;
        if (cargado && (!ultimoCargado || contenedor != ultimoContenedor))
        {
            ultimoContenedor = contenedor;
            OnModeloListo?.Invoke(contenedor);
        }
        ultimoCargado = cargado;

        // 2. ¿Cambió el modo?
        ModoVisor modo = visor.ModoActual;
        if (modo != ModoActual)
        {
            ModoActual = modo;
            OnModoCambiado?.Invoke(modo);
        }
    }
}
