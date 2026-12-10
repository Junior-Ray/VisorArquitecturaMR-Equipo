// GRUPO 2 – Catálogo híbrido: catálogo remoto de ejemplo (solo Editor)
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 2 → Generar catálogo remoto de ejemplo
// Batch: Unity.exe -batchmode -nographics -projectPath . -executeMethod ExportadorCatalogoRemoto.Generar -quit
//
// Crea en Assets/Features/ObjetosDinamicos/Remoto~/ (Unity ignora carpetas terminadas en "~"):
//   catalogo.json          manifiesto con id, sinónimos, url, sha256, bytes, triángulos y licencia
//   modelos/<id>.glb       objetos que NO vienen en el APK (velador, ropero, televisor, alfombra,
//                          escritorio, cómoda, refrigeradora, estufa, taburete, inodoro, lavatorio, espejo)
// y, si el catálogo aún no tiene urlManifiesto, lo apunta a ese catalogo.json (sirve en el Editor).
// Para las gafas hay que subir la carpeta a un hosting y poner la URL https en el catálogo.
// Los modelos externos (Kenney, Quaternius...) se agregan con Remoto~/herramientas/normalizar.mjs.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ExportadorCatalogoRemoto
{
    public const string CarpetaRemoto = "Assets/Features/ObjetosDinamicos/Remoto~";
    public const string RutaManifiesto = CarpetaRemoto + "/catalogo.json";
    private const string RutaCatalogo = "Assets/Features/ObjetosDinamicos/Resources/ObjetosDinamicos/CatalogoObjetos.asset";

    private struct Definicion
    {
        public string id, etiqueta, categoria;
        public string[] sinonimos;
        public System.Action<Transform> armar;
    }

    [MenuItem("Visor/Grupo 2/Generar catálogo remoto de ejemplo")]
    private static void GenerarDesdeMenu() { Generar(); }

    public static void Generar()
    {
        GeneradorCatalogoObjetos.CrearMateriales();
        string carpetaModelos = Path.Combine(CarpetaRemoto, "modelos");
        Directory.CreateDirectory(carpetaModelos);

        // Sinónimos: UNA palabra cada uno (el intérprete y la voz buscan palabra por palabra).
        Definicion[] defs =
        {
            new Definicion { id = "velador", etiqueta = "Velador", categoria = "dormitorio", armar = ArmarVelador,
                sinonimos = new[] { "veladores", "mesita", "mesitas", "buró", "burós", "mesilla", "mesillas", "nochero", "nocheros" } },
            new Definicion { id = "ropero", etiqueta = "Ropero", categoria = "dormitorio", armar = ArmarRopero,
                sinonimos = new[] { "roperos", "armario", "armarios", "closet", "clóset", "clósets", "guardarropa", "placard" } },
            new Definicion { id = "comoda", etiqueta = "Cómoda", categoria = "dormitorio", armar = ArmarComoda,
                sinonimos = new[] { "cómoda", "cómodas", "cajonera", "cajoneras", "chifonier" } },
            new Definicion { id = "televisor", etiqueta = "Televisor", categoria = "sala", armar = ArmarTelevisor,
                sinonimos = new[] { "televisores", "tele", "teles", "tv", "televisión", "pantalla", "pantallas" } },
            new Definicion { id = "alfombra", etiqueta = "Alfombra", categoria = "decoracion", armar = ArmarAlfombra,
                sinonimos = new[] { "alfombras", "tapete", "tapetes", "moqueta", "felpudo" } },
            new Definicion { id = "escritorio", etiqueta = "Escritorio", categoria = "oficina", armar = ArmarEscritorio,
                sinonimos = new[] { "escritorios", "pupitre", "pupitres" } },
            new Definicion { id = "refrigeradora", etiqueta = "Refrigeradora", categoria = "cocina", armar = ArmarRefrigeradora,
                sinonimos = new[] { "refrigeradoras", "refri", "refrigerador", "refrigeradores", "nevera", "neveras",
                                    "heladera", "heladeras", "frigorífico", "frigoríficos", "congeladora" } },
            new Definicion { id = "estufa", etiqueta = "Estufa", categoria = "cocina", armar = ArmarEstufa,
                sinonimos = new[] { "estufas", "cocina", "cocinas", "hornilla", "hornillas", "fogón", "horno", "hornos" } },
            new Definicion { id = "taburete", etiqueta = "Taburete", categoria = "cocina", armar = ArmarTaburete,
                sinonimos = new[] { "taburetes", "banqueta", "banquetas", "banquito", "banquitos" } },
            new Definicion { id = "inodoro", etiqueta = "Inodoro", categoria = "bano", armar = ArmarInodoro,
                sinonimos = new[] { "inodoros", "wáter", "váter", "retrete", "retretes", "sanitario", "excusado", "toilet" } },
            new Definicion { id = "lavatorio", etiqueta = "Lavatorio", categoria = "bano", armar = ArmarLavatorio,
                sinonimos = new[] { "lavatorios", "lavabo", "lavabos", "lavamanos", "pileta" } },
            new Definicion { id = "espejo", etiqueta = "Espejo", categoria = "bano", armar = ArmarEspejo,
                sinonimos = new[] { "espejos", "tocador", "luna" } },
        };

        List<ModeloRemoto> objetos = new List<ModeloRemoto>();
        foreach (Definicion d in defs)
        {
            GameObject go = new GameObject(d.id);
            d.armar(go.transform);
            byte[] glb = EscritorGLB.Generar(go, out int triangulos);
            Object.DestroyImmediate(go);

            string archivo = d.id + ".glb";
            File.WriteAllBytes(Path.Combine(carpetaModelos, archivo), glb);
            objetos.Add(new ModeloRemoto
            {
                id = d.id, etiqueta = d.etiqueta, categoria = d.categoria, sinonimos = d.sinonimos,
                url = "modelos/" + archivo, sha256 = CatalogoRemoto.Sha256(glb), bytes = glb.Length,
                triangulos = triangulos, escala = 1f, rotacionY = 0f,
                licencia = "CC0", autor = "Grupo 2 (provisional)", fuente = "Unity: primitivas"
            });
        }

        // Se conservan los objetos que el equipo haya agregado al manifiesto con normalizar.mjs.
        ManifiestoCatalogo manifiesto = File.Exists(RutaManifiesto)
            ? JsonUtility.FromJson<ManifiestoCatalogo>(File.ReadAllText(RutaManifiesto)) ?? new ManifiestoCatalogo()
            : new ManifiestoCatalogo();
        List<ModeloRemoto> final = new List<ModeloRemoto>(manifiesto.objetos ?? new ModeloRemoto[0]);
        foreach (ModeloRemoto nuevo in objetos)
        {
            int i = final.FindIndex(x => x != null && x.id == nuevo.id);
            if (i >= 0) final[i] = nuevo; else final.Add(nuevo);
        }
        manifiesto.objetos = final.ToArray();
        manifiesto.categorias = GeneradorCatalogoObjetos.Categorias;
        File.WriteAllText(RutaManifiesto, JsonUtility.ToJson(manifiesto, true) + "\n");

        CatalogoObjetos catalogo = AssetDatabase.LoadAssetAtPath<CatalogoObjetos>(RutaCatalogo);
        if (catalogo != null && string.IsNullOrEmpty(catalogo.urlManifiesto))
        {
            catalogo.urlManifiesto = RutaManifiesto;
            EditorUtility.SetDirty(catalogo);
            AssetDatabase.SaveAssets();
        }

        Debug.Log("[G2 Remoto] Catálogo remoto de ejemplo: " + objetos.Count + " modelos en " + CarpetaRemoto +
                  (catalogo != null ? " · urlManifiesto = " + catalogo.urlManifiesto : ""));
    }

    // ---------------------------------------------------------------------------------------------
    // Objetos de ejemplo (metros, base en Y = 0, frente hacia +Z)
    // ---------------------------------------------------------------------------------------------

    private static void ArmarVelador(Transform r)
    {
        GeneradorCatalogoObjetos.Cubo(r, "Cuerpo", new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.5f, 0.4f), "Madera");
        GeneradorCatalogoObjetos.Cubo(r, "Cajon", new Vector3(0f, 0.36f, 0.205f), new Vector3(0.38f, 0.15f, 0.02f), "MaderaOscura");
        GeneradorCatalogoObjetos.Cubo(r, "Tirador", new Vector3(0f, 0.36f, 0.22f), new Vector3(0.08f, 0.02f, 0.02f), "Metal");
    }

    private static void ArmarRopero(Transform r)
    {
        GeneradorCatalogoObjetos.Cubo(r, "Cuerpo", new Vector3(0f, 1.0f, 0f), new Vector3(1.0f, 2.0f, 0.55f), "Madera");
        GeneradorCatalogoObjetos.Cubo(r, "Junta", new Vector3(0f, 1.0f, 0.28f), new Vector3(0.02f, 1.9f, 0.01f), "MaderaOscura");
        GeneradorCatalogoObjetos.Cubo(r, "TiradorIzq", new Vector3(-0.06f, 1.05f, 0.29f), new Vector3(0.02f, 0.2f, 0.03f), "Metal");
        GeneradorCatalogoObjetos.Cubo(r, "TiradorDer", new Vector3(0.06f, 1.05f, 0.29f), new Vector3(0.02f, 0.2f, 0.03f), "Metal");
    }

    private static void ArmarTelevisor(Transform r)
    {
        GeneradorCatalogoObjetos.Cubo(r, "Mueble", new Vector3(0f, 0.225f, 0f), new Vector3(1.4f, 0.45f, 0.4f), "MaderaOscura");
        GeneradorCatalogoObjetos.Cubo(r, "Soporte", new Vector3(0f, 0.46f, -0.05f), new Vector3(0.25f, 0.02f, 0.15f), "Metal");
        GeneradorCatalogoObjetos.Cubo(r, "Cuello", new Vector3(0f, 0.52f, -0.08f), new Vector3(0.06f, 0.1f, 0.03f), "Metal");
        GeneradorCatalogoObjetos.Cubo(r, "Pantalla", new Vector3(0f, 0.91f, -0.05f), new Vector3(1.2f, 0.68f, 0.05f), "Metal");
    }

    private static void C(Transform r, string n, float x, float y, float z, float sx, float sy, float sz, string m)
        => GeneradorCatalogoObjetos.Cubo(r, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), m);
    private static void Cil(Transform r, string n, float x, float y, float z, float d, float alto, string m)
        => GeneradorCatalogoObjetos.Cilindro(r, n, new Vector3(x, y, z), new Vector3(d, alto, d), m);

    private static void ArmarComoda(Transform r)
    {
        C(r, "Cuerpo", 0f, 0.425f, 0f, 1.0f, 0.85f, 0.45f, "Madera");
        float[] alturas = { 0.17f, 0.43f, 0.69f };
        for (int i = 0; i < alturas.Length; i++)
        {
            C(r, "Cajon" + (i + 1), 0f, alturas[i], 0.235f, 0.94f, 0.22f, 0.02f, "MaderaOscura");
            C(r, "Tirador" + (i + 1), 0f, alturas[i], 0.25f, 0.14f, 0.02f, 0.02f, "Metal");
        }
    }

    private static void ArmarEscritorio(Transform r)
    {
        C(r, "Tablero", 0f, 0.745f, 0f, 1.2f, 0.03f, 0.6f, "Madera");
        C(r, "PataIzq1", -0.56f, 0.365f, -0.26f, 0.04f, 0.73f, 0.04f, "Metal");
        C(r, "PataIzq2", -0.56f, 0.365f, 0.26f, 0.04f, 0.73f, 0.04f, "Metal");
        C(r, "Cajonera", 0.37f, 0.365f, 0f, 0.42f, 0.73f, 0.56f, "MaderaOscura");
        C(r, "Tirador1", 0.37f, 0.6f, 0.285f, 0.12f, 0.02f, 0.02f, "Metal");
        C(r, "Tirador2", 0.37f, 0.35f, 0.285f, 0.12f, 0.02f, 0.02f, "Metal");
    }

    private static void ArmarRefrigeradora(Transform r)
    {
        C(r, "Cuerpo", 0f, 0.875f, 0f, 0.7f, 1.75f, 0.7f, "Blanco");
        C(r, "Junta", 0f, 1.2f, 0.355f, 0.68f, 0.012f, 0.012f, "Metal");
        C(r, "ManijaArriba", 0.28f, 1.45f, 0.37f, 0.03f, 0.35f, 0.03f, "Metal");
        C(r, "ManijaAbajo", 0.28f, 0.85f, 0.37f, 0.03f, 0.4f, 0.03f, "Metal");
    }

    private static void ArmarEstufa(Transform r)
    {
        C(r, "Cuerpo", 0f, 0.45f, 0f, 0.6f, 0.9f, 0.6f, "Blanco");
        C(r, "Cubierta", 0f, 0.91f, 0f, 0.6f, 0.02f, 0.6f, "Metal");
        for (int i = 0; i < 4; i++)
            Cil(r, "Hornilla" + (i + 1), i % 2 == 0 ? -0.14f : 0.14f, 0.925f, i < 2 ? -0.13f : 0.13f, 0.14f, 0.012f, "Metal");
        C(r, "PuertaHorno", 0f, 0.4f, 0.305f, 0.5f, 0.35f, 0.02f, "Metal");
    }

    private static void ArmarTaburete(Transform r)
    {
        Cil(r, "Base", 0f, 0.015f, 0f, 0.4f, 0.03f, "Metal");
        Cil(r, "Poste", 0f, 0.34f, 0f, 0.05f, 0.62f, "Metal");
        Cil(r, "Asiento", 0f, 0.67f, 0f, 0.36f, 0.05f, "Madera");
    }

    private static void ArmarInodoro(Transform r)
    {
        Cil(r, "Base", 0f, 0.2f, 0.05f, 0.36f, 0.4f, "Blanco");
        Cil(r, "Tapa", 0f, 0.41f, 0.05f, 0.38f, 0.02f, "Blanco");
        C(r, "Tanque", 0f, 0.58f, -0.2f, 0.4f, 0.36f, 0.18f, "Blanco");
        C(r, "Boton", 0f, 0.77f, -0.2f, 0.06f, 0.02f, 0.06f, "Metal");
    }

    private static void ArmarLavatorio(Transform r)
    {
        C(r, "Pedestal", 0f, 0.35f, -0.05f, 0.18f, 0.7f, 0.18f, "Blanco");
        C(r, "Lavabo", 0f, 0.775f, 0f, 0.55f, 0.15f, 0.42f, "Blanco");
        C(r, "Grifo", 0f, 0.9f, -0.15f, 0.03f, 0.12f, 0.03f, "Metal");
        C(r, "Cano", 0f, 0.95f, -0.1f, 0.03f, 0.03f, 0.1f, "Metal");
    }

    private static void ArmarEspejo(Transform r)
    {
        C(r, "Pie", 0f, 0.025f, 0f, 0.6f, 0.05f, 0.3f, "MaderaOscura");
        C(r, "Marco", 0f, 0.85f, 0f, 0.55f, 1.6f, 0.04f, "MaderaOscura");
        C(r, "Luna", 0f, 0.85f, 0.022f, 0.47f, 1.5f, 0.01f, "TelaClara");
    }

    private static void ArmarAlfombra(Transform r)
    {
        GeneradorCatalogoObjetos.Cubo(r, "Borde", new Vector3(0f, 0.006f, 0f), new Vector3(2.0f, 0.012f, 1.4f), "Terracota");
        GeneradorCatalogoObjetos.Cubo(r, "Centro", new Vector3(0f, 0.007f, 0f), new Vector3(1.8f, 0.014f, 1.2f), "Tela");
    }
}
