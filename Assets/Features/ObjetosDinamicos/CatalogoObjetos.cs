// GRUPO 2 – Integrante 1: Catálogo y diccionario
// ------------------------------------------------------------------------------------------------
// Crear el asset con: clic derecho en Assets/Features/ObjetosDinamicos/Resources/ObjetosDinamicos
//   → Create → Visor → Catalogo Objetos  → nombre exacto: CatalogoObjetos
// O generarlo con el menú Visor → Grupo 2 → Generar catálogo de prueba (prefabs provisionales).
// Reglas de cada prefab: escala real, pivote en la base, máx. ~1 500 triángulos,
// 1 material URP/Lit, un BoxCollider simple (no MeshCollider).
//
// Para agregar un objeto basta con una entrada nueva en el asset: el panel crea su botón solo
// y el intérprete lo reconoce por su id y sus sinónimos (no hay que tocar código).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

[System.Serializable]
public class EntradaObjeto
{
    [Tooltip("Nombre principal en minúsculas y sin tildes. Ej: silla")]
    public string id;

    [Tooltip("Otras formas de decirlo. Ej: sillas, asiento")]
    public string[] sinonimos;

    public GameObject prefab;

    [Tooltip("Texto para botones y mensajes, con tildes. Ej: Sofá. Si está vacío se usa el id.")]
    public string etiqueta;

    /// <summary>Etiqueta visible; si no hay, el id con la primera letra en mayúscula.</summary>
    public string NombreVisible
    {
        get
        {
            if (!string.IsNullOrEmpty(etiqueta)) return etiqueta;
            if (string.IsNullOrEmpty(id)) return "";
            return char.ToUpperInvariant(id[0]) + id.Substring(1);
        }
    }
}

[CreateAssetMenu(menuName = "Visor/Catalogo Objetos", fileName = "CatalogoObjetos")]
public class CatalogoObjetos : ScriptableObject
{
    public const string RutaResources = "ObjetosDinamicos/CatalogoObjetos";

    public List<EntradaObjeto> entradas = new List<EntradaObjeto>();

    // Índice palabra normalizada → entrada. Se arma la primera vez que se busca.
    private Dictionary<string, EntradaObjeto> indice;

    /// <summary>Devuelve la entrada cuyo id o sinónimo coincide con la palabra, o null.
    /// Normaliza (minúsculas, sin tildes) y prueba también sin la "s" / "es" final.</summary>
    public EntradaObjeto Buscar(string palabra)
    {
        if (string.IsNullOrEmpty(palabra)) return null;
        if (indice == null) ConstruirIndice();

        string p = Normalizar(palabra);
        if (p.Length == 0) return null;
        if (indice.TryGetValue(p, out EntradaObjeto e)) return e;

        // Plurales: "sillas" → "silla", "sillones" → "sillon", "luces" → "luz".
        if (p.Length > 3 && p.EndsWith("ces") && indice.TryGetValue(p.Substring(0, p.Length - 3) + "z", out e)) return e;
        if (p.Length > 3 && p.EndsWith("es") && indice.TryGetValue(p.Substring(0, p.Length - 2), out e)) return e;
        if (p.Length > 2 && p.EndsWith("s") && indice.TryGetValue(p.Substring(0, p.Length - 1), out e)) return e;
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

    /// <summary>Minúsculas, sin tildes (la ñ queda como n) y sin espacios a los lados.</summary>
    public static string Normalizar(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        string descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder sb = new StringBuilder(descompuesto.Length);
        foreach (char ch in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private void ConstruirIndice()
    {
        indice = new Dictionary<string, EntradaObjeto>();
        foreach (EntradaObjeto e in entradas)
        {
            if (e == null || string.IsNullOrEmpty(e.id)) continue;
            Agregar(e.id, e);
            if (e.sinonimos == null) continue;
            foreach (string s in e.sinonimos) Agregar(s, e);
        }
    }

    private void Agregar(string palabra, EntradaObjeto e)
    {
        string p = Normalizar(palabra);
        // El primero gana: si dos entradas comparten sinónimo, se queda la que aparece antes.
        if (p.Length > 0 && !indice.ContainsKey(p)) indice.Add(p, e);
    }

    /// <summary>Obliga a rearmar el índice (llamar después de cambiar 'entradas' por código).</summary>
    public void InvalidarIndice() { indice = null; }

    // Si se edita el asset en el Inspector, el índice se rearma en la próxima búsqueda.
    void OnValidate() { indice = null; }
    void OnEnable() { indice = null; }
}
