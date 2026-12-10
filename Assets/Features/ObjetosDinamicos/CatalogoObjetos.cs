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
//
// Catálogo HÍBRIDO (ver CATALOGO_HIBRIDO.md): una entrada puede no tener prefab y traer en su lugar
// urlModelo (un .glb normalizado). Esas entradas llegan del manifiesto remoto (urlManifiesto) y se
// descargan la primera vez que se piden (CatalogoRemoto). Las entradas locales tienen prioridad.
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

    [Tooltip("id de la categoría (pestaña del panel). Ej: sala, dormitorio, cocina. Vacío = otros.")]
    public string categoria;

    [Header("Modelo remoto (solo si no hay prefab)")]
    [Tooltip("URL del .glb normalizado (escala en metros, pivote en la base, frente +Z).")]
    public string urlModelo;

    [Tooltip("SHA-256 del .glb: si cambia, se vuelve a descargar. Vacío = no se verifica.")]
    public string hashModelo;

    [Tooltip("Corrección de escala al cargar el .glb (1 = sin cambio).")]
    public float escalaModelo = 1f;

    [Tooltip("Corrección de giro en Y al cargar el .glb (grados).")]
    public float rotacionYModelo;

    [Tooltip("Licencia del modelo (CC0, CC-BY 4.0...). CC-BY exige mostrar el autor.")]
    public string licencia;
    public string autor;

    /// <summary>true si no viene en el build y hay que descargarla.</summary>
    public bool EsRemota => prefab == null && !string.IsNullOrEmpty(urlModelo);

    /// <summary>true si se puede colocar (prefab local o .glb remoto).</summary>
    public bool TieneModelo => prefab != null || EsRemota;

    /// <summary>Crédito para mostrar si la licencia lo exige ("Autor · CC-BY 4.0"), o vacío.</summary>
    public string Credito
    {
        get
        {
            if (string.IsNullOrEmpty(licencia) || licencia.ToUpperInvariant().Contains("CC0")) return "";
            return string.IsNullOrEmpty(autor) ? licencia : autor + " · " + licencia;
        }
    }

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

/// <summary>Pestaña del panel. Los objetos la referencian por id (EntradaObjeto.categoria).</summary>
[System.Serializable]
public class CategoriaObjeto
{
    [Tooltip("Minúsculas y sin tildes. Ej: bano")]
    public string id;
    [Tooltip("Texto de la pestaña, con tildes. Ej: Baño")]
    public string etiqueta;
    [Tooltip("Palabras para «muestra ...» por voz o texto. Ej: baños, servicio")]
    public string[] sinonimos;
    [Tooltip("Orden de la pestaña (menor = más a la izquierda).")]
    public int orden;

    public string NombreVisible => !string.IsNullOrEmpty(etiqueta) ? etiqueta
        : string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1);
}

[CreateAssetMenu(menuName = "Visor/Catalogo Objetos", fileName = "CatalogoObjetos")]
public class CatalogoObjetos : ScriptableObject
{
    public const string RutaResources = "ObjetosDinamicos/CatalogoObjetos";

    public List<EntradaObjeto> entradas = new List<EntradaObjeto>();

    [Tooltip("Pestañas del panel. Un objeto cuya categoría no esté aquí igual aparece (con su id como nombre).")]
    public List<CategoriaObjeto> categorias = new List<CategoriaObjeto>();

    public const string CategoriaOtros = "otros";

    [Header("Catálogo remoto (opcional)")]
    [Tooltip("URL del manifiesto JSON (https://.../catalogo.json). Vacío = solo el catálogo local.\n" +
             "En el Editor también vale una ruta relativa al proyecto, por ejemplo:\n" +
             "Assets/Features/ObjetosDinamicos/Remoto~/catalogo.json")]
    public string urlManifiesto;

    // Índice palabra normalizada → entrada. Se arma la primera vez que se busca.
    private Dictionary<string, EntradaObjeto> indice;
    private Dictionary<string, CategoriaObjeto> indiceCategorias;

    /// <summary>Devuelve la entrada cuyo id o sinónimo coincide con la palabra, o null.
    /// Normaliza (minúsculas, sin tildes) y prueba también sin la "s" / "es" final.</summary>
    public EntradaObjeto Buscar(string palabra)
    {
        if (string.IsNullOrEmpty(palabra)) return null;
        if (indice == null) ConstruirIndice();

        return BuscarEn(indice, Normalizar(palabra));
    }

    /// <summary>Busca la palabra (ya normalizada) y, si no está, prueba sus plurales.</summary>
    private static T BuscarEn<T>(Dictionary<string, T> dic, string p) where T : class
    {
        if (p.Length == 0) return null;
        if (dic.TryGetValue(p, out T e)) return e;

        // Plurales: "sillas" → "silla", "sillones" → "sillon", "luces" → "luz".
        if (p.Length > 3 && p.EndsWith("ces") && dic.TryGetValue(p.Substring(0, p.Length - 3) + "z", out e)) return e;
        if (p.Length > 3 && p.EndsWith("es") && dic.TryGetValue(p.Substring(0, p.Length - 2), out e)) return e;
        if (p.Length > 2 && p.EndsWith("s") && dic.TryGetValue(p.Substring(0, p.Length - 1), out e)) return e;
        return null;
    }

    private static void AgregarA<T>(Dictionary<string, T> dic, string palabra, T valor)
    {
        string p = Normalizar(palabra);
        // El primero gana: si dos entradas comparten sinónimo, se queda la que aparece antes.
        if (p.Length > 0 && !dic.ContainsKey(p)) dic.Add(p, valor);
    }

    /// <summary>Categoría cuyo id, etiqueta o sinónimo coincide con la palabra (con plurales), o null.</summary>
    public CategoriaObjeto BuscarCategoria(string palabra)
    {
        if (string.IsNullOrEmpty(palabra)) return null;
        if (indiceCategorias == null)
        {
            indiceCategorias = new Dictionary<string, CategoriaObjeto>();
            foreach (CategoriaObjeto c in categorias)
            {
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                AgregarA(indiceCategorias, c.id, c);
                AgregarA(indiceCategorias, c.etiqueta, c);
                if (c.sinonimos != null) foreach (string s in c.sinonimos) AgregarA(indiceCategorias, s, c);
            }
        }
        return BuscarEn(indiceCategorias, Normalizar(palabra));
    }

    /// <summary>Categoría por id; si no está definida, una provisional con el id como nombre.</summary>
    public CategoriaObjeto CategoriaDe(EntradaObjeto e)
    {
        string id = e == null || string.IsNullOrEmpty(e.categoria) ? CategoriaOtros : Normalizar(e.categoria);
        foreach (CategoriaObjeto c in categorias) if (c != null && c.id == id) return c;
        return new CategoriaObjeto { id = id, etiqueta = id == CategoriaOtros ? "Otros" : null, orden = 1000 };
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
        // Primero los nombres propios: así un sinónimo ajeno no tapa a un objeto ("árbol" de la planta).
        foreach (EntradaObjeto e in entradas)
        {
            if (e == null || string.IsNullOrEmpty(e.id)) continue;
            Agregar(e.id, e);
            Agregar(e.etiqueta, e);
        }
        foreach (EntradaObjeto e in entradas)
        {
            if (e == null || string.IsNullOrEmpty(e.id) || e.sinonimos == null) continue;
            foreach (string s in e.sinonimos) Agregar(s, e);
        }
    }

    private void Agregar(string palabra, EntradaObjeto e) { AgregarA(indice, palabra, e); }

    /// <summary>
    /// Suma al catálogo los objetos del manifiesto remoto. Las entradas locales con prefab tienen
    /// prioridad (solo se les agregan sinónimos). Devuelve cuántas entradas se agregaron o cambiaron.
    /// </summary>
    public int Fusionar(ManifiestoCatalogo manifiesto, System.Func<string, string> resolverUrl)
    {
        if (manifiesto == null) return 0;
        int cambios = 0;
        if (manifiesto.categorias != null)
        {
            foreach (CategoriaRemota cr in manifiesto.categorias)
            {
                if (cr == null || string.IsNullOrEmpty(cr.id)) continue;
                string cid = Normalizar(cr.id);
                CategoriaObjeto c = categorias.Find(x => x != null && x.id == cid);
                if (c == null)
                {
                    c = new CategoriaObjeto { id = cid, etiqueta = cr.etiqueta, orden = cr.orden };
                    categorias.Add(c);
                    cambios++;
                }
                c.sinonimos = UnirSinonimos(c.sinonimos, cr.sinonimos);
            }
        }
        if (manifiesto.objetos == null) { InvalidarIndice(); return cambios; }
        foreach (ModeloRemoto m in manifiesto.objetos)
        {
            if (m == null || string.IsNullOrEmpty(m.id) || string.IsNullOrEmpty(m.url)) continue;
            string id = Normalizar(m.id);
            string url = resolverUrl != null ? resolverUrl(m.url) : m.url;

            EntradaObjeto e = BuscarPorId(id);
            if (e == null)
            {
                e = new EntradaObjeto { id = id };
                entradas.Add(e);
                cambios++;
            }
            else if (e.prefab == null && (e.urlModelo != url || e.hashModelo != m.sha256))
            {
                cambios++;
            }

            if (string.IsNullOrEmpty(e.etiqueta)) e.etiqueta = m.etiqueta;
            if (string.IsNullOrEmpty(e.categoria)) e.categoria = m.categoria;
            e.sinonimos = UnirSinonimos(e.sinonimos, m.sinonimos);
            if (e.prefab != null) continue; // Local primero: no se reemplaza un prefab del build.

            e.urlModelo = url;
            e.hashModelo = m.sha256;
            e.escalaModelo = m.escala > 0f ? m.escala : 1f;
            e.rotacionYModelo = m.rotacionY;
            e.licencia = m.licencia;
            e.autor = m.autor;
        }
        InvalidarIndice();
        return cambios;
    }

    private static string[] UnirSinonimos(string[] a, string[] b)
    {
        List<string> lista = new List<string>();
        if (a != null) foreach (string s in a) if (!string.IsNullOrEmpty(s) && !lista.Contains(s)) lista.Add(s);
        if (b != null) foreach (string s in b) if (!string.IsNullOrEmpty(s) && !lista.Contains(s)) lista.Add(s);
        return lista.ToArray();
    }

    /// <summary>Obliga a rearmar el índice (llamar después de cambiar 'entradas' por código).</summary>
    public void InvalidarIndice() { indice = null; indiceCategorias = null; }

    // Si se edita el asset en el Inspector, el índice se rearma en la próxima búsqueda.
    void OnValidate() { InvalidarIndice(); }
    void OnEnable() { InvalidarIndice(); }
}
