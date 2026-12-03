// GRUPO 1 – Integrante 2: Puntos válidos sobre los pisos
// ------------------------------------------------------------------------------------------------
// CONTRATO: no cambiar el nombre ni los parámetros de Buscar() sin avisar al coordinador.
//
// Pasos sugeridos (ver Docs/Equipo/Grupo1_PersonasMaqueta.md):
//   1. Rejilla de puntos sobre 'limites' (por ejemplo cada 1.5 m).
//   2. Physics.RaycastAll hacia abajo desde encima del edificio.
//   3. Aceptar golpes con normal.y > 0.7.
//   4. Espacio libre: Physics.CheckCapsule de 0.25 m de radio y 1.8 m de alto.
//   5. Solo alturas cercanas a algún valor de 'niveles' (así se evita el techo exterior).
//   6. Mezclar con 'semilla' y devolver hasta 'maximo' puntos repartidos entre pisos.
// IMPORTANTE: se llama cuando el modelo está a escala 1:1 y con colliders (OnModeloListo).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public static class BuscadorPuntosPersonas
{
    public static List<PuntoPersona> Buscar(Bounds limites, IReadOnlyList<Vector3> niveles, int maximo, int semilla)
    {
        List<PuntoPersona> puntos = new List<PuntoPersona>();

        // TODO (Integrante 2): implementar la búsqueda.

        return puntos;
    }
}
