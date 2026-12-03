// GRUPO 1 – Integrante 3: Generación
// ------------------------------------------------------------------------------------------------
// CONTRATO: Generar() crea un hijo "PersonasMaqueta" bajo el contenedor del edificio,
// instancia un prefab en cada punto y devuelve esa raíz (o null si no hay nada que generar).
//
// Pasos sugeridos:
//   1. Crear el GameObject "PersonasMaqueta" como hijo de 'contenedor' (posición/rotación/escala neutras).
//   2. Con System.Random(semilla): prefab al azar y rotación al azar en Y para cada punto.
//   3. Instanciar con la posición de MUNDO del punto (el contenedor está a escala 1:1 en este momento).
//   4. Quitar cualquier Collider que traiga el prefab.
// Mientras no existan los prefabs, prueben con GameObject.CreatePrimitive(PrimitiveType.Capsule).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public static class GeneradorPersonas
{
    public const string NombreRaiz = "PersonasMaqueta";

    public static Transform Generar(Transform contenedor, List<PuntoPersona> puntos, GameObject[] prefabs, int semilla)
    {
        if (contenedor == null || puntos == null || puntos.Count == 0) return null;

        // TODO (Integrante 3): implementar la generación.

        return null;
    }
}
