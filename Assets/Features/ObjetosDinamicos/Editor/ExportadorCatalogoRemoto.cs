// GRUPO 2 – Catálogo híbrido: catálogo remoto de ejemplo (solo Editor)
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 2 → Generar catálogo remoto de ejemplo
// Batch: Unity.exe -batchmode -nographics -projectPath . -executeMethod ExportadorCatalogoRemoto.Generar -quit
//
// Crea en Assets/Features/ObjetosDinamicos/Remoto~/ (Unity ignora carpetas terminadas en "~"):
//   catalogo.json          manifiesto con id, sinónimos, url, sha256, bytes, triángulos y licencia
//   modelos/<id>.glb       objetos que NO vienen en el APK (velador, ropero, televisor, alfombra)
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
        public string id, etiqueta;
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

        Definicion[] defs =
        {
            new Definicion { id = "velador", etiqueta = "Velador", armar = ArmarVelador,
                             sinonimos = new[] { "veladores", "mesita", "mesitas", "buró" } },
            new Definicion { id = "ropero", etiqueta = "Ropero", armar = ArmarRopero,
                             sinonimos = new[] { "roperos", "armario", "armarios", "closet", "clóset" } },
            new Definicion { id = "televisor", etiqueta = "Televisor", armar = ArmarTelevisor,
                             sinonimos = new[] { "televisores", "tele", "tv", "televisión" } },
            new Definicion { id = "alfombra", etiqueta = "Alfombra", armar = ArmarAlfombra,
                             sinonimos = new[] { "alfombras", "tapete", "tapetes" } },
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
                id = d.id, etiqueta = d.etiqueta, sinonimos = d.sinonimos,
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

    private static void ArmarAlfombra(Transform r)
    {
        GeneradorCatalogoObjetos.Cubo(r, "Borde", new Vector3(0f, 0.006f, 0f), new Vector3(2.0f, 0.012f, 1.4f), "Terracota");
        GeneradorCatalogoObjetos.Cubo(r, "Centro", new Vector3(0f, 0.007f, 0f), new Vector3(1.8f, 0.014f, 1.2f), "Tela");
    }
}
