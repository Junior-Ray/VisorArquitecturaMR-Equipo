// GRUPO 2 – Catálogo híbrido: pruebas (solo Editor)
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 2 → Probar catálogo remoto
// Batch (SIN -quit: la prueba es asíncrona y cierra Unity al terminar):
//   Unity.exe -batchmode -nographics -projectPath . -executeMethod PruebasCatalogoRemoto.Ejecutar -logFile g2_remoto.log
//
// Usa Remoto~/catalogo.json (generarlo antes con "Generar catálogo remoto de ejemplo") y una caché
// temporal en Temp/, así que no toca la caché real ni el asset del catálogo.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class PruebasCatalogoRemoto
{
    private static readonly List<string> fallos = new List<string>();
    private static int correctas;
    private static double limite;

    [MenuItem("Visor/Grupo 2/Probar catálogo remoto")]
    public static async void Ejecutar()
    {
        fallos.Clear();
        correctas = 0;
        // Por si algo se cuelga en modo batch.
        limite = EditorApplication.timeSinceStartup + 120.0;
        EditorApplication.update += Vigilar;

        try { await Probar(); }
        catch (System.Exception ex) { fallos.Add("Excepción: " + ex); }

        EditorApplication.update -= Vigilar;
        int total = correctas + fallos.Count;
        string resumen = "[G2 Pruebas] Catálogo remoto: " + correctas + "/" + total + " comprobaciones correctas.";
        if (fallos.Count == 0) Debug.Log(resumen);
        else Debug.LogError(resumen + "\n  FALLA: " + string.Join("\n  FALLA: ", fallos));
        if (Application.isBatchMode) EditorApplication.Exit(fallos.Count == 0 ? 0 : 1);
    }

    private static void Vigilar()
    {
        if (EditorApplication.timeSinceStartup < limite) return;
        Debug.LogError("[G2 Pruebas] Catálogo remoto: tiempo agotado.");
        if (Application.isBatchMode) EditorApplication.Exit(2);
    }

    private static void Comprobar(bool ok, string que)
    {
        if (ok) correctas++;
        else fallos.Add(que);
    }

    private static async Task Probar()
    {
        if (!File.Exists(ExportadorCatalogoRemoto.RutaManifiesto))
        {
            fallos.Add("No existe " + ExportadorCatalogoRemoto.RutaManifiesto + ". Genera el catálogo remoto de ejemplo.");
            return;
        }

        CatalogoObjetos asset = Resources.Load<CatalogoObjetos>(CatalogoObjetos.RutaResources);
        CatalogoObjetos catalogo = asset != null ? Object.Instantiate(asset) : ScriptableObject.CreateInstance<CatalogoObjetos>();
        catalogo.urlManifiesto = ExportadorCatalogoRemoto.RutaManifiesto;
        int locales = catalogo.entradas.Count;
        ManifiestoCatalogo leido = JsonUtility.FromJson<ManifiestoCatalogo>(File.ReadAllText(ExportadorCatalogoRemoto.RutaManifiesto));
        int nuevosEsperados = 0;
        foreach (ModeloRemoto m in leido.objetos) if (catalogo.BuscarPorId(m.id) == null) nuevosEsperados++;

        string cache = Path.GetFullPath(Path.Combine("Temp", "G2_CacheRemoto"));
        if (Directory.Exists(cache)) Directory.Delete(cache, true);

        // 1. Manifiesto: se fusiona sin pisar los objetos locales.
        CatalogoRemoto remoto = new CatalogoRemoto(catalogo, cache);
        int cambios = await remoto.CargarManifiestoAsync();
        Comprobar(cambios >= nuevosEsperados && nuevosEsperados >= 12,
                  "El manifiesto debería agregar ≥ 12 objetos (nuevos: " + nuevosEsperados + ", cambios: " + cambios + "). " + remoto.UltimoError);
        Comprobar(catalogo.entradas.Count == locales + nuevosEsperados, "Cantidad de entradas tras fusionar.");
        EntradaObjeto refri = catalogo.BuscarPorId("refrigeradora");
        Comprobar(refri != null && refri.categoria == "cocina", "La categoría del manifiesto debe llegar a la entrada.");
        Comprobar(catalogo.BuscarCategoria("baños") != null, "Las categorías deben poder buscarse.");
        EntradaObjeto silla = catalogo.BuscarPorId("silla");
        Comprobar(silla == null || silla.prefab != null, "La silla local debe conservar su prefab.");
        Comprobar(File.Exists(Path.Combine(cache, "manifiesto.json")), "Debe guardar una copia del manifiesto.");

        // 2. El intérprete reconoce los objetos nuevos por id y sinónimos.
        Comprobar(InterpreteComandos.Interpretar("pon un velador", catalogo).idObjeto == "velador", "«pon un velador»");
        Comprobar(InterpreteComandos.Interpretar("coloca la tele", catalogo).idObjeto == "televisor", "«coloca la tele»");
        Comprobar(InterpreteComandos.Interpretar("Armarios.", catalogo).idObjeto == "ropero", "«Armarios.»");
        Comprobar(InterpreteComandos.Interpretar("agrega un tapete", catalogo).idObjeto == "alfombra", "«agrega un tapete»");
        Comprobar(InterpreteComandos.Interpretar("ponme una nevera", catalogo).idObjeto == "refrigeradora", "«ponme una nevera»");
        Comprobar(InterpreteComandos.Interpretar("pon una cocina", catalogo).idObjeto == "estufa", "«pon una cocina» → estufa");
        Comprobar(InterpreteComandos.Interpretar("muestra la cocina", catalogo).idCategoria == "cocina", "«muestra la cocina» → pestaña");
        Comprobar(InterpreteComandos.Interpretar("coloca un wáter", catalogo).idObjeto == "inodoro", "«coloca un wáter»");

        // 3. Descarga + SHA-256 + glTFast + normalización.
        EntradaObjeto velador = catalogo.BuscarPorId("velador");
        Comprobar(velador != null && velador.EsRemota, "El velador debe ser remoto.");
        if (velador != null)
        {
            bool ok = await remoto.PrepararAsync(velador);
            Comprobar(ok, "Preparar velador: " + remoto.ErrorDe(velador));
            if (ok)
            {
                BoxCollider caja = velador.prefab.GetComponent<BoxCollider>();
                Comprobar(caja != null, "La plantilla debe tener un BoxCollider en la raíz.");
                if (caja != null)
                {
                    Vector3 t = caja.size;
                    Comprobar(Mathf.Abs(t.x - 0.45f) < 0.01f && Mathf.Abs(t.y - 0.5f) < 0.01f && Mathf.Abs(t.z - 0.42f) < 0.02f,
                              "Tamaño del velador ≈ 0.45 × 0.5 × 0.42 m (es " + t.ToString("F3") + ").");
                    Comprobar(Mathf.Abs(caja.center.y - caja.size.y * 0.5f) < 0.005f && Mathf.Abs(caja.center.x) < 0.005f,
                              "Pivote en la base y centrado (centro " + caja.center.ToString("F3") + ").");
                }
                Comprobar(velador.prefab.GetComponentsInChildren<Renderer>(true).Length > 0, "La plantilla debe tener renderers.");
                Comprobar(Directory.GetFiles(Path.Combine(cache, "modelos"), "velador_*.glb").Length == 1, "El .glb debe quedar en la caché.");
            }
        }

        // 4. Dos pedidos a la vez comparten la descarga; un hash incorrecto se rechaza.
        EntradaObjeto ropero = catalogo.BuscarPorId("ropero");
        if (ropero != null)
        {
            Task<bool> a = remoto.PrepararAsync(ropero);
            Task<bool> b = remoto.PrepararAsync(ropero);
            Comprobar(a == b, "Pedidos simultáneos deben compartir la misma tarea.");
            Comprobar(await a, "Preparar ropero: " + remoto.ErrorDe(ropero));
        }
        EntradaObjeto alfombra = catalogo.BuscarPorId("alfombra");
        if (alfombra != null)
        {
            alfombra.hashModelo = new string('0', 64);
            Comprobar(!await remoto.PrepararAsync(alfombra), "Un SHA-256 incorrecto debe rechazar el archivo.");
            Comprobar(remoto.ErrorDe(alfombra).Contains("SHA-256"), "El error debe mencionar el SHA-256.");
        }

        // 5. Sin conexión: con un manifiesto inalcanzable se usa la copia guardada.
        CatalogoObjetos otro = ScriptableObject.CreateInstance<CatalogoObjetos>();
        otro.urlManifiesto = "http://127.0.0.1:9/no-existe/catalogo.json";
        CatalogoRemoto sinRed = new CatalogoRemoto(otro, cache) { timeoutSegundos = 3 };
        int cambiosSinRed = await sinRed.CargarManifiestoAsync();
        Comprobar(cambiosSinRed >= 4 && sinRed.ManifiestoDesdeCache, "Sin conexión debe usar el manifiesto guardado.");

        remoto.Liberar();
        sinRed.Liberar();
        Object.DestroyImmediate(catalogo);
        Object.DestroyImmediate(otro);
    }
}
