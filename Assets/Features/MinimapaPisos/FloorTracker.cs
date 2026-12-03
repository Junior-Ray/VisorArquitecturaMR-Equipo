// GRUPO 3 – Integrante 1: FloorTracker (posición, orientación y piso actual)
// ------------------------------------------------------------------------------------------------
// CONTRATO: las propiedades y eventos estáticos de abajo. Los demás SOLO los leen/escuchan.
//
// Pasos sugeridos (ver Docs/Equipo/Grupo3_MinimapaPisos.md):
//   1. OnModeloListo: leer NivelesEdificio, TotalPisos = Count (mínimo 1), disparar OnPisosDetectados.
//   2. Cada 0.1 s (no cada frame): piso candidato = último nivel con niveles[i].y - 0.12 <= pies.y + 0.5
//      (pies = OrigenJugador.position).
//   3. Histéresis: cambiar de piso solo si el candidato se mantiene 0.3 s → OnPisoCambiado.
//   4. PosicionNormalizada = InverseLerp de X y Z dentro de LimitesModelo.
//   5. Yaw = ángulo del forward de CamaraPrincipal proyectado en el plano (0 = +Z del mundo).
// ------------------------------------------------------------------------------------------------
using System;
using UnityEngine;

public class FloorTracker : MonoBehaviour
{
    public static int PisoActual { get; private set; }
    public static int TotalPisos { get; private set; }
    /// <summary>Y de la losa del piso actual (mundo). Lo usa la cámara del minimapa.</summary>
    public static float AlturaPisoActual { get; private set; }
    /// <summary>0..1 en X y Z dentro de LimitesModelo.</summary>
    public static Vector2 PosicionNormalizada { get; private set; }
    /// <summary>Grados, 0 = +Z del mundo.</summary>
    public static float Yaw { get; private set; }

    public static event Action<int> OnPisosDetectados;   // total de pisos
    public static event Action<int> OnPisoCambiado;      // nuevo piso (0 = planta baja)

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
    }

    void OnEnable() { VisorEventos.OnModeloListo += AlCargarModelo; }
    void OnDisable() { VisorEventos.OnModeloListo -= AlCargarModelo; }

    private void AlCargarModelo(Transform contenedor)
    {
        // TODO (Integrante 1): leer NivelesEdificio y avisar.
        // TotalPisos = ...; OnPisosDetectados?.Invoke(TotalPisos);
    }

    void Update()
    {
        // TODO (Integrante 1): cada 0.1 s calcular posición, yaw y piso con histéresis.
        // Al cambiar: PisoActual = nuevo; AlturaPisoActual = ...; OnPisoCambiado?.Invoke(PisoActual);
    }
}
