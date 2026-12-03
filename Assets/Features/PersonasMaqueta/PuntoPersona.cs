// GRUPO 1 – Integrante 2
// Un lugar válido donde puede ir una persona (mundo, escala 1:1).
using UnityEngine;

public struct PuntoPersona
{
    /// <summary>Posición sobre la losa, en coordenadas de mundo a escala 1:1.</summary>
    public Vector3 posicion;

    /// <summary>Índice del piso en NivelesEdificio (0 = planta baja).</summary>
    public int piso;
}
