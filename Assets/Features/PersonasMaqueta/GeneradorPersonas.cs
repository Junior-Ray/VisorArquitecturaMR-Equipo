// GRUPO 1 – Integrante 3: Generación
// ------------------------------------------------------------------------------------------------
// CONTRATO: Generar() crea un hijo "PersonasMaqueta" bajo el contenedor del edificio,
// instancia un prefab en cada punto y devuelve esa raíz (o null si no hay nada que generar).
//
//  - Prefab y giro en Y al azar con System.Random(semilla): misma semilla = mismo resultado.
//  - Los puntos vienen en coordenadas de MUNDO. Se convierten a locales de la raíz con
//    InverseTransformPoint, así que también funciona si el contenedor está escalado o girado
//    (por ejemplo, al regenerar con la tecla P en Modo Maqueta).
//  - Se quitan los colliders (el visor los volvería a encender al salir de la maqueta) y las sombras.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class GeneradorPersonas
{
    public const string NombreRaiz = "PersonasMaqueta";

    public static Transform Generar(Transform contenedor, List<PuntoPersona> puntos, GameObject[] prefabs, int semilla)
    {
        if (contenedor == null || puntos == null || puntos.Count == 0) return null;

        var validos = new List<GameObject>();
        if (prefabs != null) foreach (GameObject p in prefabs) if (p != null) validos.Add(p);
        if (validos.Count == 0) return null;

        Transform raiz = new GameObject(NombreRaiz).transform;
        raiz.SetParent(contenedor, false);
        raiz.localPosition = Vector3.zero;
        raiz.localRotation = Quaternion.identity;
        raiz.localScale = Vector3.one;

        var azar = new System.Random(semilla);
        for (int i = 0; i < puntos.Count; i++)
        {
            GameObject prefab = validos[azar.Next(validos.Count)];
            float giro = (float)(azar.NextDouble() * 360.0);

            GameObject persona = Object.Instantiate(prefab, raiz, false);
            persona.name = prefab.name;
            Transform t = persona.transform;
            t.localPosition = raiz.InverseTransformPoint(puntos[i].posicion);
            t.localRotation = Quaternion.Euler(0f, giro, 0f);
            t.localScale = prefab.transform.localScale;

            QuitarCollidersYSombras(persona);
        }

        return raiz;
    }

    private static void QuitarCollidersYSombras(GameObject persona)
    {
        foreach (Collider c in persona.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false; // por si Destroy se aplica al final del frame
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }
        foreach (Renderer r in persona.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
