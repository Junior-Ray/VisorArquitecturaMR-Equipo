// GRUPO 2 – Integrante 3: Colocación en la escena
// ------------------------------------------------------------------------------------------------
// CONTRATO: Colocar / EliminarUltimo / EliminarTodo / RotarUltimo.
//
// Funcionamiento de Colocar:
//   1. Rayo: con gafas, RayoPuntero (mando derecho); sin gafas, el centro de la cámara (donde miras).
//   2. Se recorre lo que toca el rayo, de cerca a lejos. Vale el primer impacto del edificio
//      (hijo de ContenedorModelo, fuera de ObjetosAgregados) con normal.y > 0.7 (piso).
//      Si lo primero que toca es una pared, se deja de buscar (no se coloca detrás de paredes).
//   3. Sin piso válido: punto 2 m frente a la cámara (o antes, si hay una pared) bajado al piso.
//   4. Se instancia bajo ContenedorModelo/ObjetosAgregados, mirando al usuario (solo giro en Y),
//      y se apoya por la base (min.y de los bounds de sus renderers = piso).
//   5. Si choca con una pared u otro objeto se acerca al usuario en pasos de 0.25 m (máx. 2 m);
//      si no hay lugar, se destruye y Colocar devuelve false (motivo en UltimoError).
// Los objetos colocados van en la capa "Ignore Raycast": bloquean el paso (CharacterController),
// pero el sensor de escalones y el puntero del visor no los ven (el usuario no se sube a una mesa).
// En Modo Maqueta NO se coloca: el visor apaga los colliders del edificio.
// ------------------------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class ColocadorObjetos : MonoBehaviour
{
    public const string NombreRaiz = "ObjetosAgregados";

    [Header("Búsqueda del piso")]
    [Tooltip("Alcance del rayo para colocar (m).")]
    public float distanciaMaxima = 10f;
    [Tooltip("Si el rayo no toca piso, se coloca a esta distancia frente a la cámara (m).")]
    public float distanciaFrente = 2f;
    [Tooltip("Normal mínima en Y para considerar una superficie como piso.")]
    public float normalMinimaPiso = 0.7f;

    [Header("Choques con paredes")]
    [Tooltip("La caja de choque se levanta esto sobre el piso para no tocarlo (m).")]
    public float elevacionChequeo = 0.05f;
    [Tooltip("Margen horizontal que se descuenta de la caja para tolerar objetos pegados a la pared (m).")]
    public float holgura = 0.02f;
    public float pasoAcercar = 0.25f;
    public float maximoAcercar = 2f;

    private readonly List<GameObject> colocados = new List<GameObject>();
    private readonly RaycastHit[] impactos = new RaycastHit[32];
    private readonly Collider[] solapes = new Collider[16];
    private static readonly Predicate<GameObject> EsNulo = o => o == null;

    private int capaObjetos;
    private int mascaraChoque;

    /// <summary>Motivo del último fallo de Colocar (vacío si salió bien).</summary>
    public string UltimoError { get; private set; } = "";

    /// <summary>Objetos colocados que siguen existiendo.</summary>
    public int Cantidad { get { Limpiar(); return colocados.Count; } }

    /// <summary>Último objeto colocado, o null.</summary>
    public GameObject Ultimo { get { Limpiar(); return colocados.Count > 0 ? colocados[colocados.Count - 1] : null; } }

    void Awake()
    {
        capaObjetos = LayerMask.NameToLayer("Ignore Raycast");
        // Edificio (capas normales) + otros objetos colocados (Ignore Raycast).
        mascaraChoque = Physics.DefaultRaycastLayers | (1 << capaObjetos);
    }

    void OnEnable() { VisorEventos.OnModeloListo += AlCargarModelo; }
    void OnDisable() { VisorEventos.OnModeloListo -= AlCargarModelo; }

    // Al cargar otro .glb el contenedor anterior (con sus objetos) ya se destruyó.
    private void AlCargarModelo(Transform contenedor) { colocados.Clear(); }

    /// <summary>Coloca el objeto en el piso. Devuelve false si no pudo.</summary>
    public bool Colocar(EntradaObjeto entrada)
    {
        UltimoError = "";
        if (entrada == null || entrada.prefab == null) { UltimoError = "El objeto no tiene prefab en el catálogo."; return false; }

        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        Transform raiz = ObtenerRaiz();
        if (visor == null || raiz == null || visor.CamaraPrincipal == null) { UltimoError = "No hay modelo cargado."; return false; }

        Transform contenedor = visor.ContenedorModelo;
        Transform cam = visor.CamaraPrincipal.transform;
        Vector3 frente = cam.forward;
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.0001f) frente = Vector3.forward;
        frente.Normalize();

        Ray rayo = UnityEngine.XR.XRSettings.isDeviceActive ? visor.RayoPuntero : new Ray(cam.position, cam.forward);
        if (!BuscarPiso(rayo, distanciaMaxima, contenedor, raiz, out Vector3 punto))
        {
            // Plan B: frente al usuario, sin pasar de la primera pared.
            float distancia = distanciaFrente;
            if (BuscarPrimerImpacto(new Ray(cam.position, frente), distanciaFrente, contenedor, raiz, out RaycastHit pared))
                distancia = Mathf.Max(0.5f, pared.distance - 0.4f);

            Vector3 arriba = cam.position + frente * distancia;
            if (!BuscarPiso(new Ray(arriba, Vector3.down), 50f, contenedor, raiz, out punto))
            {
                UltimoError = "No encontré piso. Apunta al suelo.";
                return false;
            }
        }

        // Mirando al usuario (el frente de los prefabs es +Z).
        Vector3 haciaUsuario = cam.position - punto;
        haciaUsuario.y = 0f;
        if (haciaUsuario.sqrMagnitude < 0.0001f) haciaUsuario = -frente;
        haciaUsuario.Normalize();

        GameObject obj = Instantiate(entrada.prefab, raiz);
        obj.name = entrada.id;
        AsignarCapa(obj.transform, capaObjetos);
        obj.transform.SetPositionAndRotation(punto, Quaternion.LookRotation(haciaUsuario, Vector3.up));
        float alturaBase = AlturaBase(obj, punto.y);

        // Si choca, se acerca al usuario paso a paso.
        int pasos = Mathf.FloorToInt(maximoAcercar / pasoAcercar + 0.001f);
        for (int i = 0; i <= pasos; i++)
        {
            Vector3 candidato = punto + haciaUsuario * (pasoAcercar * i);
            if (i > 0)
            {
                // El piso puede cambiar de altura (escalón): se vuelve a buscar debajo.
                Ray abajo = new Ray(new Vector3(candidato.x, punto.y + 1f, candidato.z), Vector3.down);
                if (!BuscarPiso(abajo, 2f, contenedor, raiz, out candidato)) continue;
            }
            obj.transform.position = candidato + Vector3.up * alturaBase;
            if (!HayChoque(obj, contenedor))
            {
                colocados.Add(obj);
                return true;
            }
        }

        Destroy(obj);
        UltimoError = "No hay espacio libre ahí.";
        return false;
    }

    public void EliminarUltimo()
    {
        Limpiar();
        if (colocados.Count == 0) return;
        int i = colocados.Count - 1;
        Destroy(colocados[i]);
        colocados.RemoveAt(i);
    }

    public void EliminarTodo()
    {
        Limpiar();
        foreach (GameObject o in colocados) Destroy(o);
        colocados.Clear();
    }

    public void RotarUltimo(float grados)
    {
        GameObject o = Ultimo;
        if (o != null) o.transform.Rotate(0f, grados, 0f, Space.World);
    }

    /// <summary>Devuelve (o crea) el hijo ObjetosAgregados del edificio actual. Null si no hay modelo.</summary>
    protected Transform ObtenerRaiz()
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || visor.ContenedorModelo == null) return null;

        Transform raiz = visor.ContenedorModelo.Find(NombreRaiz);
        if (raiz == null)
        {
            raiz = new GameObject(NombreRaiz).transform;
            raiz.SetParent(visor.ContenedorModelo, false);
        }
        return raiz;
    }

    // ---------------------------------------------------------------------------------------------

    private void Limpiar() { colocados.RemoveAll(EsNulo); }

    /// <summary>Primer impacto del edificio a lo largo del rayo; true solo si es piso.</summary>
    private bool BuscarPiso(Ray rayo, float distancia, Transform contenedor, Transform raiz, out Vector3 punto)
    {
        punto = Vector3.zero;
        if (!BuscarPrimerImpacto(rayo, distancia, contenedor, raiz, out RaycastHit hit)) return false;
        if (hit.normal.y <= normalMinimaPiso) return false; // Pared o techo: no se busca más allá.
        punto = hit.point;
        return true;
    }

    /// <summary>Impacto más cercano contra el edificio (ignora objetos colocados, triggers y lo que no sea del .glb).</summary>
    private bool BuscarPrimerImpacto(Ray rayo, float distancia, Transform contenedor, Transform raiz, out RaycastHit mejor)
    {
        mejor = default;
        int n = Physics.RaycastNonAlloc(rayo, impactos, distancia, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float menor = float.MaxValue;
        bool encontrado = false;
        for (int i = 0; i < n; i++)
        {
            Transform t = impactos[i].collider.transform;
            if (!t.IsChildOf(contenedor) || t.IsChildOf(raiz)) continue;
            if (impactos[i].distance < menor)
            {
                menor = impactos[i].distance;
                mejor = impactos[i];
                encontrado = true;
            }
        }
        return encontrado;
    }

    /// <summary>Distancia del pivote a la base visible del objeto (para que min.y quede en el piso).</summary>
    private static float AlturaBase(GameObject obj, float pisoY)
    {
        Renderer[] rs = obj.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return 0f;
        float minY = float.MaxValue;
        foreach (Renderer r in rs) minY = Mathf.Min(minY, r.bounds.min.y);
        return pisoY - minY;
    }

    /// <summary>¿La caja del objeto (levantada sobre el piso) toca una pared u otro objeto colocado?</summary>
    private bool HayChoque(GameObject obj, Transform contenedor)
    {
        Vector3 centro;
        Vector3 medio;
        Quaternion giro;
        BoxCollider caja = obj.GetComponent<BoxCollider>();
        if (caja != null)
        {
            Vector3 escala = obj.transform.lossyScale;
            centro = obj.transform.TransformPoint(caja.center);
            medio = Vector3.Scale(caja.size, escala) * 0.5f;
            giro = obj.transform.rotation;
        }
        else
        {
            Bounds b = BoundsRenderers(obj);
            centro = b.center;
            medio = b.extents;
            giro = Quaternion.identity;
        }

        centro.y += elevacionChequeo * 0.5f;
        medio.y = Mathf.Max(0.01f, medio.y - elevacionChequeo * 0.5f);
        medio.x = Mathf.Max(0.01f, medio.x - holgura);
        medio.z = Mathf.Max(0.01f, medio.z - holgura);

        int n = Physics.OverlapBoxNonAlloc(centro, medio, solapes, giro, mascaraChoque, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Transform t = solapes[i].transform;
            if (t.IsChildOf(obj.transform)) continue;   // El propio objeto.
            if (!t.IsChildOf(contenedor)) continue;     // Jugador, suelo de seguridad, etc.
            return true;
        }
        return false;
    }

    private static Bounds BoundsRenderers(GameObject obj)
    {
        Renderer[] rs = obj.GetComponentsInChildren<Renderer>();
        Bounds b = new Bounds(obj.transform.position, Vector3.zero);
        for (int i = 0; i < rs.Length; i++)
        {
            if (i == 0) b = rs[i].bounds;
            else b.Encapsulate(rs[i].bounds);
        }
        return b;
    }

    private static void AsignarCapa(Transform t, int capa)
    {
        if (capa < 0) return;
        t.gameObject.layer = capa;
        for (int i = 0; i < t.childCount; i++) AsignarCapa(t.GetChild(i), capa);
    }
}
