// GRUPO 3 – Integrante 1: FloorTracker (posición, orientación y piso actual)
// ------------------------------------------------------------------------------------------------
// CONTRATO: las propiedades y eventos estáticos de abajo. Los demás SOLO los leen/escuchan.
//
// Funcionamiento (ver Docs/Equipo/Grupo3_MinimapaPisos.md):
//   1. OnModeloListo: lee NivelesEdificio y LimitesModelo, TotalPisos = Count (mínimo 1), calcula
//      AreaMapa, dispara OnPisosDetectados y fuerza un primer cálculo del piso (OnPisoCambiado).
//   2. Cada 0.1 s (no cada frame) y solo en Modo Peatón: piso candidato = último nivel con
//      niveles[i].y - 0.12 <= pies.y + 0.5 (pies = OrigenJugador.position).
//   3. Histéresis: cambia de piso solo si el candidato se mantiene 0.3 s → OnPisoCambiado.
//   4. PosicionNormalizada = InverseLerp de X y Z dentro de AreaMapa (cuadrado que ve el minimapa).
//   5. Yaw = ángulo del forward de CamaraPrincipal proyectado en el plano (0 = +Z del mundo).
// ------------------------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class FloorTracker : MonoBehaviour
{
    /// <summary>Margen alrededor del edificio en el minimapa (1.05 = 5 % más grande).</summary>
    public const float MargenMapa = 1.05f;

    /// <summary>Distancia entre el punto de NivelesEdificio y su losa (lo fija el visor).</summary>
    private const float AlturaSobreLosa = 0.12f;

    public static int PisoActual { get; private set; }
    public static int TotalPisos { get; private set; }
    /// <summary>Y de la losa del piso actual (mundo). Lo usa la cámara del minimapa.</summary>
    public static float AlturaPisoActual { get; private set; }
    /// <summary>0..1 en X y Z dentro de AreaMapa (0,0 = esquina -X/-Z; 1,1 = esquina +X/+Z).</summary>
    public static Vector2 PosicionNormalizada { get; private set; }
    /// <summary>Grados, 0 = +Z del mundo.</summary>
    public static float Yaw { get; private set; }

    /// <summary>
    /// Cuadrado en X/Z del mundo (x = X, y = Z) centrado en LimitesModelo.center, de lado
    /// max(size.x, size.z) * MargenMapa. Es exactamente lo que muestra la cámara del minimapa.
    /// </summary>
    public static Rect AreaMapa { get; private set; }

    public static event Action<int> OnPisosDetectados;   // total de pisos
    public static event Action<int> OnPisoCambiado;      // nuevo piso (0 = planta baja)

    [Tooltip("Cada cuántos segundos se recalcula posición, giro y piso.")]
    public float intervalo = 0.1f;

    [Tooltip("Segundos que el piso candidato debe mantenerse antes de cambiar (evita parpadeo en escaleras).")]
    public float tiempoHisteresis = 0.3f;

    [Tooltip("Tolerancia sobre los pies: un piso cuenta si su losa está como máximo esta altura por encima.")]
    public float toleranciaPies = 0.5f;

    private VisorArquitecturaManager visor;
    private float acumulado;
    private int pisoPendiente = -1;
    private float tiempoPendiente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        OnPisosDetectados = null;
        OnPisoCambiado = null;
        PisoActual = 0;
        TotalPisos = 0;
        AlturaPisoActual = 0f;
        PosicionNormalizada = Vector2.zero;
        Yaw = 0f;
        AreaMapa = new Rect(0f, 0f, 0f, 0f);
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
        if (!ObtenerVisor()) return;

        IReadOnlyList<Vector3> niveles = visor.NivelesEdificio;
        TotalPisos = Mathf.Max(1, niveles != null ? niveles.Count : 0);

        Bounds b = visor.LimitesModelo;
        float lado = Mathf.Max(b.size.x, b.size.z) * MargenMapa;
        if (lado <= 0f) lado = 1f;
        AreaMapa = new Rect(b.center.x - lado * 0.5f, b.center.z - lado * 0.5f, lado, lado);

        OnPisosDetectados?.Invoke(TotalPisos);

        // Primer cálculo inmediato (sin histéresis); avisa aunque sea la planta baja.
        Recalcular(true);
    }

    private void AlCambiarModo(ModoVisor modo)
    {
        // Al volver a Peatón el usuario pudo haber cambiado de altura: recalcular ya.
        if (modo == ModoVisor.Peaton) Recalcular(true);
    }

    void Update()
    {
        acumulado += Time.deltaTime;
        if (acumulado < intervalo) return;
        acumulado = 0f;

        if (!ObtenerVisor() || visor.ModoActual != ModoVisor.Peaton) return;
        Recalcular(false);
    }

    private bool ObtenerVisor()
    {
        if (visor == null) visor = VisorArquitecturaManager.Instancia;
        return visor != null;
    }

    /// <summary>Calcula posición, giro y piso. Con forzar = true ignora la histéresis y siempre avisa.</summary>
    private void Recalcular(bool forzar)
    {
        if (!ObtenerVisor() || !visor.ModeloCargado) return;
        Transform origen = visor.OrigenJugador;
        if (origen == null) return;

        Vector3 pies = origen.position;

        // --- Posición dentro del cuadrado del minimapa ---
        Rect a = AreaMapa;
        if (a.width > 0f)
        {
            PosicionNormalizada = new Vector2(
                Mathf.Clamp01(Mathf.InverseLerp(a.xMin, a.xMax, pies.x)),
                Mathf.Clamp01(Mathf.InverseLerp(a.yMin, a.yMax, pies.z)));
        }

        // --- Orientación de la cabeza en el plano ---
        Camera cam = visor.CamaraPrincipal;
        if (cam != null)
        {
            Vector3 f = cam.transform.forward;
            if (f.x * f.x + f.z * f.z > 0.0001f) Yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        // --- Piso por altura de los pies ---
        IReadOnlyList<Vector3> niveles = visor.NivelesEdificio;
        int candidato = CalcularCandidato(niveles, pies.y);

        if (forzar)
        {
            pisoPendiente = -1;
            CambiarPiso(candidato, niveles);
            return;
        }

        if (candidato == PisoActual)
        {
            pisoPendiente = -1;
            return;
        }

        // Histéresis: el candidato debe mantenerse tiempoHisteresis seguidos.
        if (candidato != pisoPendiente)
        {
            pisoPendiente = candidato;
            tiempoPendiente = Time.time;
            return;
        }

        if (Time.time - tiempoPendiente >= tiempoHisteresis)
        {
            pisoPendiente = -1;
            CambiarPiso(candidato, niveles);
        }
    }

    private int CalcularCandidato(IReadOnlyList<Vector3> niveles, float yPies)
    {
        int candidato = 0;
        if (niveles == null) return candidato;
        for (int i = 0; i < niveles.Count; i++)
        {
            if (niveles[i].y - AlturaSobreLosa <= yPies + toleranciaPies) candidato = i;
        }
        return candidato;
    }

    private void CambiarPiso(int piso, IReadOnlyList<Vector3> niveles)
    {
        PisoActual = piso;
        if (niveles != null && piso < niveles.Count) AlturaPisoActual = niveles[piso].y - AlturaSobreLosa;
        else AlturaPisoActual = visor.LimitesModelo.min.y;
        OnPisoCambiado?.Invoke(PisoActual);
    }
}
