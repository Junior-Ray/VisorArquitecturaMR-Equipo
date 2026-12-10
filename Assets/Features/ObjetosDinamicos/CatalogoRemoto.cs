// GRUPO 2 – Catálogo híbrido: modelos remotos con caché (ver CATALOGO_HIBRIDO.md)
// ------------------------------------------------------------------------------------------------
// 1. CargarManifiestoAsync: descarga catalogo.json (urlManifiesto del catálogo) y lo FUSIONA con el
//    catálogo local. Guarda una copia: sin internet se usa el último manifiesto descargado.
// 2. PrepararAsync(entrada): la primera vez que se pide un objeto remoto descarga su .glb, verifica el
//    SHA-256, lo guarda en persistentDataPath y lo carga con glTFast (el mismo cargador del visor).
//    El resultado es una PLANTILLA inactiva que se asigna a entrada.prefab: desde ahí el colocador
//    la trata igual que un prefab local (Instantiate). Las siguientes veces no se descarga nada.
// 3. Red de seguridad al cargar: centra el modelo con el pivote en la base, aplica escala/giro del
//    manifiesto, quita sombras proyectadas y crea un BoxCollider en la raíz.
// Es una clase normal (no MonoBehaviour) para poder probarla desde el Editor (PruebasCatalogoRemoto).
// ------------------------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

public class CatalogoRemoto
{
    public int timeoutSegundos = 15;
    public long maximoBytes = 20L * 1024 * 1024;
    [Tooltip("Solo avisa en la consola si un modelo pasa de esta cantidad (rendimiento en Quest).")]
    public int maximoTriangulos = 5000;

    private readonly CatalogoObjetos catalogo;
    private readonly string carpeta;
    private readonly Dictionary<string, Task<bool>> enCurso = new Dictionary<string, Task<bool>>();
    private readonly Dictionary<string, GltfImport> importaciones = new Dictionary<string, GltfImport>();
    private readonly Dictionary<string, string> errores = new Dictionary<string, string>();
    private Transform deposito;

    /// <summary>Motivo del último fallo al cargar el manifiesto.</summary>
    public string UltimoError { get; private set; } = "";

    /// <summary>true si el último manifiesto vino de la copia guardada (sin conexión).</summary>
    public bool ManifiestoDesdeCache { get; private set; }

    public CatalogoRemoto(CatalogoObjetos catalogo, string carpetaCache = null)
    {
        this.catalogo = catalogo;
        carpeta = carpetaCache ?? Path.Combine(Application.persistentDataPath, "ObjetosDinamicos");
    }

    /// <summary>Motivo por el que no se pudo preparar ese objeto (vacío si no falló).</summary>
    public string ErrorDe(EntradaObjeto e)
    {
        return e != null && errores.TryGetValue(e.id, out string m) ? m : "";
    }

    // ---------------------------------------------------------------------------------------------
    // Manifiesto
    // ---------------------------------------------------------------------------------------------

    /// <summary>Descarga y fusiona el manifiesto. Devuelve cuántas entradas cambiaron, o -1 si falló.</summary>
    public async Task<int> CargarManifiestoAsync()
    {
        UltimoError = "";
        ManifiestoDesdeCache = false;
        if (catalogo == null) return 0;
        string url = ResolverUrlManifiesto(catalogo.urlManifiesto);
        if (url == null) return 0;

        string rutaCache = Path.Combine(carpeta, "manifiesto.json");
        byte[] datos = await Descargar(url, 1024 * 1024);
        string texto;
        if (datos != null)
        {
            texto = Encoding.UTF8.GetString(datos);
            Directory.CreateDirectory(carpeta);
            File.WriteAllText(rutaCache, texto);
        }
        else if (File.Exists(rutaCache))
        {
            texto = File.ReadAllText(rutaCache);
            ManifiestoDesdeCache = true;
        }
        else
        {
            return -1; // UltimoError ya dice por qué.
        }

        ManifiestoCatalogo m;
        try { m = JsonUtility.FromJson<ManifiestoCatalogo>(texto); }
        catch (Exception ex) { UltimoError = "El manifiesto no es un JSON válido: " + ex.Message; return -1; }

        return catalogo.Fusionar(m, u => ResolverRelativa(url, u));
    }

    /// <summary>URL absoluta del manifiesto. En el Editor acepta rutas relativas a la carpeta del proyecto.</summary>
    public static string ResolverUrlManifiesto(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        valor = valor.Trim();
        if (valor.Contains("://")) return valor;

        string baseRuta = Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, ".."))
            : Application.persistentDataPath;
        string ruta = Path.IsPathRooted(valor) ? valor : Path.Combine(baseRuta, valor);
        return new Uri(Path.GetFullPath(ruta)).AbsoluteUri;
    }

    private static string ResolverRelativa(string urlBase, string url)
    {
        if (string.IsNullOrEmpty(url) || url.Contains("://")) return url;
        return new Uri(new Uri(urlBase), url).AbsoluteUri;
    }

    // ---------------------------------------------------------------------------------------------
    // Modelos
    // ---------------------------------------------------------------------------------------------

    /// <summary>Deja entrada.prefab listo (descargando el .glb si hace falta). true si se puede colocar.</summary>
    public Task<bool> PrepararAsync(EntradaObjeto e)
    {
        if (e == null) return Task.FromResult(false);
        if (e.prefab != null) return Task.FromResult(true);
        if (!e.EsRemota) { errores[e.id] = "No tiene prefab ni URL de modelo."; return Task.FromResult(false); }

        // Dos pedidos seguidos del mismo objeto comparten la misma descarga.
        if (enCurso.TryGetValue(e.id, out Task<bool> t)) return t;
        t = PrepararInterno(e);
        enCurso[e.id] = t;
        return t;
    }

    private async Task<bool> PrepararInterno(EntradaObjeto e)
    {
        bool ok = false;
        try
        {
            ok = await CargarPlantilla(e);
            return ok;
        }
        catch (Exception ex)
        {
            errores[e.id] = "Error al cargar el modelo: " + ex.Message;
            Debug.LogWarning("[G2 Remoto] " + e.id + ": " + ex);
            return false;
        }
        finally
        {
            // Si falló, el próximo pedido vuelve a intentar.
            if (!ok) enCurso.Remove(e.id);
        }
    }

    private async Task<bool> CargarPlantilla(EntradaObjeto e)
    {
        errores.Remove(e.id);
        string hash = (e.hashModelo ?? "").Trim().ToLowerInvariant();
        string sufijo = hash.Length >= 12 ? hash.Substring(0, 12) : "sinhash";
        string carpetaModelos = Path.Combine(carpeta, "modelos");
        string ruta = Path.Combine(carpetaModelos, e.id + "_" + sufijo + ".glb");

        if (!File.Exists(ruta))
        {
            byte[] datos = await Descargar(e.urlModelo, maximoBytes);
            if (datos == null) { errores[e.id] = UltimoError; return false; }
            if (hash.Length > 0 && Sha256(datos) != hash)
            {
                errores[e.id] = "El archivo descargado no coincide con el del manifiesto (SHA-256).";
                return false;
            }
            Directory.CreateDirectory(carpetaModelos);
            BorrarVersionesViejas(carpetaModelos, e.id);
            File.WriteAllBytes(ruta, datos);
        }

        // En Play: el agente por defecto reparte la carga entre frames (FPS estables en Quest).
        // En el Editor sin Play (pruebas) ese agente no se puede crear: se carga de una vez.
        GltfImport gltf = Application.isPlaying ? new GltfImport() : new GltfImport(deferAgent: new UninterruptedDeferAgent());
        if (!await gltf.Load(ruta))
        {
            gltf.Dispose();
            File.Delete(ruta); // Probablemente corrupto: que se descargue de nuevo la próxima vez.
            errores[e.id] = "El .glb no se pudo leer.";
            return false;
        }

        GameObject raiz = new GameObject("G2_Plantilla_" + e.id);
        raiz.transform.SetParent(Deposito(), false);
        Transform modelo = new GameObject("Modelo").transform;
        modelo.SetParent(raiz.transform, false);
        modelo.localRotation = Quaternion.Euler(0f, e.rotacionYModelo, 0f);
        modelo.localScale = Vector3.one * (e.escalaModelo > 0f ? e.escalaModelo : 1f);

        if (!await gltf.InstantiateMainSceneAsync(modelo))
        {
            Destruir(raiz);
            gltf.Dispose();
            errores[e.id] = "El .glb no tiene escena para instanciar.";
            return false;
        }

        int triangulos = Normalizar(raiz.transform, modelo);
        if (triangulos > maximoTriangulos)
            Debug.LogWarning("[G2 Remoto] " + e.id + " tiene " + triangulos + " triángulos (recomendado ≤ " +
                             maximoTriangulos + " en Quest).");

        importaciones[e.id] = gltf; // Mantiene vivas mallas, materiales y texturas de la plantilla.
        e.prefab = raiz.gameObject;
        return true;
    }

    /// <summary>Pivote en la base y centrado en XZ, sin sombras proyectadas y con un BoxCollider. Devuelve triángulos.</summary>
    private static int Normalizar(Transform raiz, Transform modelo)
    {
        Bounds b = BoundsLocales(raiz, out int triangulos);
        modelo.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        b.center -= new Vector3(b.center.x, b.min.y, b.center.z);

        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        foreach (Collider c in raiz.GetComponentsInChildren<Collider>(true)) Destruir(c);

        BoxCollider caja = raiz.gameObject.AddComponent<BoxCollider>();
        caja.center = b.center;
        caja.size = b.size;
        return triangulos;
    }

    /// <summary>Caja de las mallas en el espacio de 'raiz' (sirve aunque la jerarquía esté inactiva).</summary>
    private static Bounds BoundsLocales(Transform raiz, out int triangulos)
    {
        triangulos = 0;
        bool primero = true;
        Bounds total = new Bounds(Vector3.zero, Vector3.zero);
        Matrix4x4 aLocal = raiz.worldToLocalMatrix;

        void Sumar(Mesh malla, Transform t, ref int tris)
        {
            if (malla == null) return;
            for (int s = 0; s < malla.subMeshCount; s++) tris += (int)(malla.GetIndexCount(s) / 3);
            Matrix4x4 m = aLocal * t.localToWorldMatrix;
            Bounds mb = malla.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 esquina = mb.center + Vector3.Scale(mb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(esquina);
                if (primero) { total = new Bounds(p, Vector3.zero); primero = false; }
                else total.Encapsulate(p);
            }
        }

        foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>(true)) Sumar(mf.sharedMesh, mf.transform, ref triangulos);
        foreach (SkinnedMeshRenderer sm in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Sumar(sm.sharedMesh, sm.transform, ref triangulos);
        return total;
    }

    private Transform Deposito()
    {
        if (deposito != null) return deposito;
        // Inactivo: las plantillas no se ven ni chocan; Instantiate crea copias que el colocador activa.
        GameObject go = new GameObject("G2_ModelosRemotos");
        go.SetActive(false);
        if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(go);
        deposito = go.transform;
        return deposito;
    }

    /// <summary>Libera las plantillas y los recursos de glTFast.</summary>
    public void Liberar()
    {
        foreach (GltfImport g in importaciones.Values) g.Dispose();
        importaciones.Clear();
        enCurso.Clear();
        if (deposito != null) Destruir(deposito.gameObject);
        deposito = null;
    }

    // ---------------------------------------------------------------------------------------------
    // Utilidades
    // ---------------------------------------------------------------------------------------------

    private async Task<byte[]> Descargar(string url, long limite)
    {
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = timeoutSegundos;
            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            while (!op.isDone)
            {
                if ((long)req.downloadedBytes > limite)
                {
                    req.Abort();
                    UltimoError = "El archivo pasa del límite de " + (limite / (1024 * 1024)) + " MB.";
                    return null;
                }
                await Task.Yield();
            }

            if (req.result != UnityWebRequest.Result.Success)
            {
                UltimoError = "No se pudo descargar (" + (req.responseCode > 0 ? "HTTP " + req.responseCode : req.error) + ").";
                Debug.LogWarning("[G2 Remoto] " + url + " → " + req.error);
                return null;
            }
            return req.downloadHandler.data;
        }
    }

    private static void Destruir(UnityEngine.Object o)
    {
        if (Application.isPlaying) UnityEngine.Object.Destroy(o);
        else UnityEngine.Object.DestroyImmediate(o);
    }

    public static string Sha256(byte[] datos)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] h = sha.ComputeHash(datos);
            StringBuilder sb = new StringBuilder(h.Length * 2);
            foreach (byte x in h) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }
    }

    private static void BorrarVersionesViejas(string carpetaModelos, string id)
    {
        foreach (string f in Directory.GetFiles(carpetaModelos, id + "_*.glb"))
        {
            try { File.Delete(f); } catch (IOException) { }
        }
    }
}
