// GRUPO 2 – Integrante 1: Generador del catálogo de prueba
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 2 → Generar catálogo de prueba
// Batch: Unity.exe -batchmode -nographics -projectPath . -executeMethod GeneradorCatalogoObjetos.Generar -quit
//
// Arma prefabs low-poly con primitivas de Unity (escala real, pivote en la base, frente hacia +Z),
// un material URP/Lit por color y el asset CatalogoObjetos con id, sinónimos y prefab.
// Se puede ejecutar varias veces: sobrescribe los prefabs (mismo GUID), reutiliza los materiales y
// en el catálogo solo actualiza las entradas de esta lista (las que el equipo agregue a mano se respetan).
//
// Los prefabs son PROVISIONALES: para reemplazarlos por modelos mejores basta con cambiar el campo
// 'prefab' de la entrada en el asset (sin tocar código). Si se vuelve a ejecutar el generador,
// las entradas cuyo prefab ya no sea el provisional NO se pisan.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class GeneradorCatalogoObjetos
{
    private const string RutaBase = "Assets/Features/ObjetosDinamicos/Resources/ObjetosDinamicos";
    private const string RutaPrefabs = RutaBase + "/Prefabs";
    private const string RutaMateriales = RutaBase + "/Materiales";
    private const string RutaCatalogo = RutaBase + "/CatalogoObjetos.asset";

    private static Dictionary<string, Material> materiales;

    [MenuItem("Visor/Grupo 2/Generar catálogo de prueba")]
    private static void GenerarDesdeMenu() { Generar(); }

    public static void Generar()
    {
        AsegurarCarpeta(RutaPrefabs);
        AsegurarCarpeta(RutaMateriales);
        CrearMateriales();

        CatalogoObjetos catalogo = AssetDatabase.LoadAssetAtPath<CatalogoObjetos>(RutaCatalogo);
        if (catalogo == null)
        {
            catalogo = ScriptableObject.CreateInstance<CatalogoObjetos>();
            AssetDatabase.CreateAsset(catalogo, RutaCatalogo);
        }

        RegistrarCategorias(catalogo);

        // Sinónimos: UNA palabra cada uno (el intérprete y la voz buscan palabra por palabra).
        // Los plurales en -s / -es / -ces se reconocen solos, pero se listan para la gramática de voz.
        Registrar(catalogo, "silla", "Silla", "comedor", ArmarSilla,
                  new[] { "sillas", "asiento", "asientos", "silleta", "silletas" });
        Registrar(catalogo, "mesa", "Mesa", "comedor", ArmarMesa,
                  new[] { "mesas", "mesón", "mesones" },
                  retirar: new[] { "escritorio" }); // Ahora es un objeto propio (catálogo remoto).
        Registrar(catalogo, "sofa", "Sofá", "sala", ArmarSofa,
                  new[] { "sofás", "sillón", "sillones", "mueble", "muebles", "canapé", "diván", "sofacama" });
        Registrar(catalogo, "cama", "Cama", "dormitorio", ArmarCama,
                  new[] { "camas", "catre", "catres", "colchón", "colchones" });
        Registrar(catalogo, "planta", "Planta", "decoracion", ArmarPlanta,
                  new[] { "plantas", "maceta", "macetas", "macetero", "árbol", "árboles", "arbusto", "flor", "flores" });
        Registrar(catalogo, "lampara", "Lámpara", "iluminacion", ArmarLampara,
                  new[] { "lámpara", "lámparas", "luz", "luces", "foco", "focos", "farol", "faroles", "lamparita" });
        Registrar(catalogo, "banca", "Banca", "exterior", ArmarBanca,
                  new[] { "bancas", "banco", "bancos", "banquillo", "banquillos", "poyo" });
        Registrar(catalogo, "estante", "Estante", "oficina", ArmarEstante,
                  new[] { "estantes", "librero", "libreros", "repisa", "repisas", "estantería", "estanterías", "anaquel" });

        catalogo.InvalidarIndice();
        EditorUtility.SetDirty(catalogo);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[G2 Objetos] Catálogo de prueba generado: " + catalogo.entradas.Count + " entradas en " + RutaCatalogo);
    }

    // ---------------------------------------------------------------------------------------------
    // Catálogo
    // ---------------------------------------------------------------------------------------------

    /// <summary>Pestañas del panel (las comparte el catálogo remoto de ejemplo).</summary>
    internal static readonly CategoriaRemota[] Categorias =
    {
        new CategoriaRemota { id = "sala", etiqueta = "Sala", orden = 1,
            sinonimos = new[] { "salas", "living", "estar", "recibidor" } },
        new CategoriaRemota { id = "comedor", etiqueta = "Comedor", orden = 2, sinonimos = new[] { "comedores" } },
        new CategoriaRemota { id = "dormitorio", etiqueta = "Dormitorio", orden = 3,
            sinonimos = new[] { "dormitorios", "cuarto", "cuartos", "habitación", "habitaciones", "recámara", "alcoba" } },
        new CategoriaRemota { id = "cocina", etiqueta = "Cocina", orden = 4, sinonimos = new[] { "cocinas" } },
        new CategoriaRemota { id = "bano", etiqueta = "Baño", orden = 5, sinonimos = new[] { "baños", "servicio", "servicios" } },
        new CategoriaRemota { id = "oficina", etiqueta = "Oficina", orden = 6,
            sinonimos = new[] { "oficinas", "estudio", "despacho", "trabajo" } },
        new CategoriaRemota { id = "exterior", etiqueta = "Exterior", orden = 7,
            sinonimos = new[] { "exteriores", "jardín", "jardines", "patio", "patios", "terraza", "afuera" } },
        new CategoriaRemota { id = "iluminacion", etiqueta = "Iluminación", orden = 8, sinonimos = new[] { "luces" } },
        new CategoriaRemota { id = "decoracion", etiqueta = "Decoración", orden = 9,
            sinonimos = new[] { "decoraciones", "adornos", "decorado" } },
        new CategoriaRemota { id = CatalogoObjetos.CategoriaOtros, etiqueta = "Otros", orden = 99, sinonimos = new string[0] },
    };

    private static void RegistrarCategorias(CatalogoObjetos catalogo)
    {
        foreach (CategoriaRemota d in Categorias)
        {
            CategoriaObjeto c = catalogo.categorias.Find(x => x != null && x.id == d.id);
            if (c == null)
            {
                c = new CategoriaObjeto { id = d.id, etiqueta = d.etiqueta, orden = d.orden };
                catalogo.categorias.Add(c);
            }
            if (string.IsNullOrEmpty(c.etiqueta)) c.etiqueta = d.etiqueta;
            c.sinonimos = Unir(c.sinonimos, d.sinonimos);
        }
    }

    private static void Registrar(CatalogoObjetos catalogo, string id, string etiqueta, string categoria,
                                  System.Action<Transform> armar, string[] sinonimos, string[] retirar = null)
    {
        string rutaPrefab = RutaPrefabs + "/" + id + ".prefab";

        EntradaObjeto entrada = catalogo.BuscarPorId(id);
        if (entrada == null)
        {
            entrada = new EntradaObjeto { id = id };
            catalogo.entradas.Add(entrada);
        }

        // Si el equipo ya puso un modelo definitivo en esta entrada, no se toca su prefab.
        bool esProvisional = entrada.prefab == null || AssetDatabase.GetAssetPath(entrada.prefab) == rutaPrefab;
        if (esProvisional) entrada.prefab = CrearPrefab(id, rutaPrefab, armar);

        if (string.IsNullOrEmpty(entrada.etiqueta)) entrada.etiqueta = etiqueta;
        if (string.IsNullOrEmpty(entrada.categoria)) entrada.categoria = categoria;
        entrada.sinonimos = Unir(entrada.sinonimos, sinonimos);
        if (retirar != null)
        {
            List<string> lista = new List<string>(entrada.sinonimos);
            lista.RemoveAll(x => System.Array.IndexOf(retirar, x) >= 0);
            entrada.sinonimos = lista.ToArray();
        }
    }

    /// <summary>Sinónimos existentes + los de la lista, sin repetir.</summary>
    private static string[] Unir(string[] existentes, string[] nuevos)
    {
        List<string> lista = new List<string>();
        if (existentes != null)
            foreach (string s in existentes) if (!string.IsNullOrEmpty(s) && !lista.Contains(s)) lista.Add(s);
        foreach (string s in nuevos) if (!lista.Contains(s)) lista.Add(s);
        return lista.ToArray();
    }

    private static GameObject CrearPrefab(string id, string ruta, System.Action<Transform> armar)
    {
        GameObject raiz = new GameObject(id);
        armar(raiz.transform);

        // Un solo BoxCollider en la raíz que envuelve todas las piezas.
        Bounds b = new Bounds();
        bool primero = true;
        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>())
        {
            if (primero) { b = r.bounds; primero = false; }
            else b.Encapsulate(r.bounds);
        }
        BoxCollider col = raiz.AddComponent<BoxCollider>();
        col.center = b.center;
        col.size = b.size;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
        Object.DestroyImmediate(raiz);
        return prefab;
    }

    // ---------------------------------------------------------------------------------------------
    // Piezas y materiales
    // ---------------------------------------------------------------------------------------------

    /// <summary>Crea una primitiva sin collider ni sombra proyectada. 'centro' y 'tamano' en metros.</summary>
    internal static void Pieza(Transform padre, string nombre, PrimitiveType tipo, Vector3 centro, Vector3 tamano,
                              string material, float rotY = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = centro;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        // El cilindro de Unity mide 2 de alto con escala 1.
        go.transform.localScale = tipo == PrimitiveType.Cylinder ? new Vector3(tamano.x, tamano.y * 0.5f, tamano.z) : tamano;

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = materiales[material];
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    internal static void Cubo(Transform p, string n, Vector3 c, Vector3 t, string m) => Pieza(p, n, PrimitiveType.Cube, c, t, m);
    internal static void Cilindro(Transform p, string n, Vector3 c, Vector3 t, string m) => Pieza(p, n, PrimitiveType.Cylinder, c, t, m);

    internal static void CrearMateriales()
    {
        materiales = new Dictionary<string, Material>();
        DefinirMaterial("Madera", new Color(0.62f, 0.44f, 0.27f));
        DefinirMaterial("MaderaOscura", new Color(0.36f, 0.24f, 0.15f));
        DefinirMaterial("Tela", new Color(0.33f, 0.42f, 0.55f));
        DefinirMaterial("TelaClara", new Color(0.55f, 0.63f, 0.74f));
        DefinirMaterial("Blanco", new Color(0.92f, 0.92f, 0.9f));
        DefinirMaterial("Metal", new Color(0.25f, 0.26f, 0.28f), 0.6f, 0.7f);
        DefinirMaterial("Verde", new Color(0.24f, 0.55f, 0.25f));
        DefinirMaterial("Terracota", new Color(0.74f, 0.38f, 0.24f));
        DefinirMaterial("Pantalla", new Color(1f, 0.93f, 0.75f), 0.3f, 0f, new Color(0.6f, 0.52f, 0.35f));
    }

    private static void DefinirMaterial(string nombre, Color color, float suavidad = 0.25f, float metalico = 0f, Color? emision = null)
    {
        string ruta = RutaMateriales + "/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetColor("_Color", color); // Propiedad heredada: así Unity no la reescribe en cada ejecución.
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", metalico);
        if (emision.HasValue)
        {
            m.SetColor("_EmissionColor", emision.Value);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        materiales[nombre] = m;
    }

    internal static void AsegurarCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int i = ruta.LastIndexOf('/');
        string padre = ruta.Substring(0, i);
        AsegurarCarpeta(padre);
        AssetDatabase.CreateFolder(padre, ruta.Substring(i + 1));
    }

    // ---------------------------------------------------------------------------------------------
    // Objetos (medidas en metros, base en Y = 0, frente hacia +Z)
    // ---------------------------------------------------------------------------------------------

    private static void ArmarSilla(Transform r)
    {
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -0.19f : 0.19f;
            float z = (i < 2) ? -0.19f : 0.19f;
            Cubo(r, "Pata" + (i + 1), new Vector3(x, 0.225f, z), new Vector3(0.04f, 0.45f, 0.04f), "Madera");
        }
        Cubo(r, "Asiento", new Vector3(0f, 0.475f, 0f), new Vector3(0.44f, 0.05f, 0.44f), "Madera");
        Cubo(r, "Respaldo", new Vector3(0f, 0.75f, -0.2f), new Vector3(0.44f, 0.5f, 0.04f), "Madera");
    }

    private static void ArmarMesa(Transform r)
    {
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -0.55f : 0.55f;
            float z = (i < 2) ? -0.35f : 0.35f;
            Cubo(r, "Pata" + (i + 1), new Vector3(x, 0.355f, z), new Vector3(0.06f, 0.71f, 0.06f), "MaderaOscura");
        }
        Cubo(r, "Tablero", new Vector3(0f, 0.73f, 0f), new Vector3(1.2f, 0.04f, 0.8f), "Madera");
    }

    private static void ArmarSofa(Transform r)
    {
        Cubo(r, "Base", new Vector3(0f, 0.21f, 0f), new Vector3(1.9f, 0.42f, 0.85f), "Tela");
        Cubo(r, "Cojin", new Vector3(0f, 0.48f, 0.06f), new Vector3(1.6f, 0.12f, 0.7f), "TelaClara");
        Cubo(r, "Respaldo", new Vector3(0f, 0.645f, -0.325f), new Vector3(1.9f, 0.45f, 0.2f), "Tela");
        Cubo(r, "BrazoIzq", new Vector3(-0.875f, 0.55f, 0.06f), new Vector3(0.15f, 0.26f, 0.73f), "Tela");
        Cubo(r, "BrazoDer", new Vector3(0.875f, 0.55f, 0.06f), new Vector3(0.15f, 0.26f, 0.73f), "Tela");
    }

    private static void ArmarCama(Transform r)
    {
        Cubo(r, "Base", new Vector3(0f, 0.15f, 0f), new Vector3(1.5f, 0.3f, 2.0f), "Madera");
        Cubo(r, "Colchon", new Vector3(0f, 0.4f, 0.02f), new Vector3(1.4f, 0.2f, 1.9f), "Blanco");
        Cubo(r, "Manta", new Vector3(0f, 0.515f, 0.35f), new Vector3(1.42f, 0.03f, 1.2f), "Tela");
        Cubo(r, "Almohada", new Vector3(0f, 0.55f, -0.7f), new Vector3(0.9f, 0.1f, 0.35f), "Blanco");
        Cubo(r, "Cabecera", new Vector3(0f, 0.5f, -0.98f), new Vector3(1.5f, 1.0f, 0.06f), "MaderaOscura");
    }

    private static void ArmarPlanta(Transform r)
    {
        Cilindro(r, "Maceta", new Vector3(0f, 0.175f, 0f), new Vector3(0.35f, 0.35f, 0.35f), "Terracota");
        Cilindro(r, "Tallo", new Vector3(0f, 0.6f, 0f), new Vector3(0.04f, 0.5f, 0.04f), "MaderaOscura");
        Pieza(r, "Follaje", PrimitiveType.Sphere, new Vector3(0f, 1.05f, 0f), new Vector3(0.6f, 0.6f, 0.6f), "Verde");
    }

    private static void ArmarLampara(Transform r)
    {
        // Lámpara de pie. Sin componente Light (rendimiento en Quest): la pantalla usa emisión.
        Cilindro(r, "Base", new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.04f, 0.3f), "Metal");
        Cilindro(r, "Poste", new Vector3(0f, 0.74f, 0f), new Vector3(0.03f, 1.4f, 0.03f), "Metal");
        Cilindro(r, "Pantalla", new Vector3(0f, 1.55f, 0f), new Vector3(0.4f, 0.3f, 0.4f), "Pantalla");
    }

    private static void ArmarBanca(Transform r)
    {
        Cubo(r, "PataIzq", new Vector3(-0.65f, 0.2025f, 0f), new Vector3(0.05f, 0.405f, 0.36f), "Metal");
        Cubo(r, "PataDer", new Vector3(0.65f, 0.2025f, 0f), new Vector3(0.05f, 0.405f, 0.36f), "Metal");
        Cubo(r, "Asiento", new Vector3(0f, 0.43f, 0f), new Vector3(1.5f, 0.05f, 0.4f), "Madera");
        Cubo(r, "SoporteIzq", new Vector3(-0.65f, 0.61f, -0.18f), new Vector3(0.05f, 0.32f, 0.04f), "Metal");
        Cubo(r, "SoporteDer", new Vector3(0.65f, 0.61f, -0.18f), new Vector3(0.05f, 0.32f, 0.04f), "Metal");
        Cubo(r, "Respaldo", new Vector3(0f, 0.68f, -0.2f), new Vector3(1.5f, 0.2f, 0.04f), "Madera");
    }

    private static void ArmarEstante(Transform r)
    {
        Cubo(r, "LateralIzq", new Vector3(-0.435f, 0.9f, 0f), new Vector3(0.03f, 1.8f, 0.35f), "Madera");
        Cubo(r, "LateralDer", new Vector3(0.435f, 0.9f, 0f), new Vector3(0.03f, 1.8f, 0.35f), "Madera");
        Cubo(r, "Fondo", new Vector3(0f, 0.9f, -0.165f), new Vector3(0.84f, 1.8f, 0.02f), "MaderaOscura");
        float[] alturas = { 0.015f, 0.45f, 0.9f, 1.35f, 1.785f };
        for (int i = 0; i < alturas.Length; i++)
            Cubo(r, "Repisa" + (i + 1), new Vector3(0f, alturas[i], 0f), new Vector3(0.84f, 0.03f, 0.33f), "Madera");

        // Unos "libros" para que se lea como librero.
        Cubo(r, "Libros1", new Vector3(-0.2f, 0.58f, 0f), new Vector3(0.3f, 0.23f, 0.22f), "Tela");
        Cubo(r, "Libros2", new Vector3(0.15f, 1.03f, 0f), new Vector3(0.4f, 0.23f, 0.22f), "Terracota");
        Cubo(r, "Libros3", new Vector3(-0.1f, 1.48f, 0f), new Vector3(0.35f, 0.23f, 0.22f), "Verde");
    }
}
