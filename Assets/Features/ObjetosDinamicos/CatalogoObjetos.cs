// GRUPO 2 – Integrante 1: Catálogo y diccionario
// ------------------------------------------------------------------------------------------------
// Crear el asset con: clic derecho en Assets/Features/ObjetosDinamicos/Resources/ObjetosDinamicos
//   → Create → Visor → Catalogo Objetos  → nombre exacto: CatalogoObjetos
// Reglas de cada prefab: escala real, pivote en la base, máx. ~1 500 triángulos,
// 1 material URP/Lit, un BoxCollider simple (no MeshCollider).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EntradaObjeto
{
    [Tooltip("Nombre principal en minúsculas y sin tildes. Ej: silla")]
    public string id;

    [Tooltip("Otras formas de decirlo. Ej: sillas, asiento")]
    public string[] sinonimos;

    public GameObject prefab;
}

[CreateAssetMenu(menuName = "Visor/Catalogo Objetos", fileName = "CatalogoObjetos")]
public class CatalogoObjetos : ScriptableObject
{
    public const string RutaResources = "ObjetosDinamicos/CatalogoObjetos";

    public List<EntradaObjeto> entradas = new List<EntradaObjeto>();

    /// <summary>Devuelve la entrada cuyo id o sinónimo coincide con la palabra (ya normalizada), o null.</summary>
    public EntradaObjeto Buscar(string palabra)
    {
        if (string.IsNullOrEmpty(palabra)) return null;

        // TODO (Integrante 1): buscar también por sinónimos y probar sin la "s" final.
        foreach (EntradaObjeto e in entradas)
        {
            if (e != null && e.id == palabra) return e;
        }
        return null;
    }

    /// <summary>Busca por id exacto (lo usa el colocador).</summary>
    public EntradaObjeto BuscarPorId(string id)
    {
        foreach (EntradaObjeto e in entradas)
        {
            if (e != null && e.id == id) return e;
        }
        return null;
    }
}
