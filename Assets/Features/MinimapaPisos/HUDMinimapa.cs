// GRUPO 3 – Integrante 3: HUD VR y visibilidad
// ------------------------------------------------------------------------------------------------
// CONTRATO: entregar ZonaMapa y ZonaBarra lo antes posible (existen desde Awake).
//
// Funcionamiento:
//   1. En Awake se arma el Canvas World Space (fondo, marco, ZonaMapa y ZonaBarra), oculto.
//   2. Cuando VisorArquitecturaManager.Instancia.CamaraPrincipal existe, el Canvas se hace hijo de la
//      cámara, abajo a la izquierda (posición local (-0.16, -0.12, 0.45), escala 0.0005).
//      Referencia en el visor: InicializarVinetaConfort() en VisorArquitecturaManager.Locomotion.cs.
//   3. Visible solo en Modo Peatón (VisorEventos.OnModoCambiado) usando canvas.enabled.
//   4. Material con ZTest Always (AplicarMaterial) para que las paredes cercanas no tapen el HUD.
//      Todo lo que se dibuje en el HUD (barra, minimapa, flecha) debe pasar por AplicarMaterial.
// Sin GraphicRaycaster ni raycastTarget: el HUD no intercepta el puntero del visor.
// Screen Space NO se ve en las gafas.
// ------------------------------------------------------------------------------------------------
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class HUDMinimapa : MonoBehaviour
{
    public static HUDMinimapa Instancia { get; private set; }

    /// <summary>Aquí van el RawImage del minimapa (Int. 5) y la flecha (Int. 4).</summary>
    public RectTransform ZonaMapa { get; private set; }

    /// <summary>Aquí van los segmentos de pisos (Int. 2).</summary>
    public RectTransform ZonaBarra { get; private set; }

    [Header("Posición respecto a la cámara (ajustar probando en las gafas)")]
    public Vector3 posicionLocal = new Vector3(-0.16f, -0.12f, 0.45f);
    public float escala = 0.0005f;

    [Header("Tamaño en unidades del Canvas")]
    public Vector2 tamanoCanvas = new Vector2(360f, 280f);
    public float ladoMapa = 256f;
    public float anchoBarra = 56f;
    public float margen = 16f;

    [Header("Colores")]
    public Color colorMarco = new Color(0.75f, 0.8f, 0.85f, 0.55f);
    public Color colorFondo = new Color(0.04f, 0.05f, 0.07f, 0.72f);

    private Canvas canvas;
    private RectTransform rtCanvas;
    private bool pegadoACamara;
    private float esperaReintento;
    private Material materialUI;
    private Material materialTexto;
    private int capaUI;

    void Awake()
    {
        Instancia = this;
        capaUI = LayerMask.NameToLayer("UI");
        CrearMaterial();
        ConstruirCanvas();
    }

    void OnEnable() { VisorEventos.OnModoCambiado += AlCambiarModo; }
    void OnDisable() { VisorEventos.OnModoCambiado -= AlCambiarModo; }

    void Start()
    {
        IntentarPegarACamara();
    }

    void Update()
    {
        // Solo trabaja hasta que la cámara del visor esté lista (reintenta cada 0.25 s); después no hace nada.
        if (pegadoACamara) return;
        esperaReintento -= Time.deltaTime;
        if (esperaReintento > 0f) return;
        esperaReintento = 0.25f;
        IntentarPegarACamara();
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (rtCanvas != null) Destroy(rtCanvas.gameObject);
        if (materialUI != null) Destroy(materialUI);
        if (materialTexto != null) Destroy(materialTexto);
    }

    private void AlCambiarModo(ModoVisor modo)
    {
        ActualizarVisibilidad(modo);
    }

    private void ActualizarVisibilidad(ModoVisor modo)
    {
        if (canvas != null) canvas.enabled = pegadoACamara && modo == ModoVisor.Peaton;
    }

    /// <summary>
    /// Aplica el material del HUD (ZTest Always) y la capa UI a cualquier Graphic del HUD.
    /// Lo usan FloorUI, MinimapaCamara y MarcadorJugador para sus propios elementos.
    /// </summary>
    public void AplicarMaterial(Graphic g)
    {
        if (g == null) return;
        g.raycastTarget = false;
        if (capaUI >= 0) g.gameObject.layer = capaUI;

        if (g is TMP_Text texto)
        {
            // TextMeshPro usa el material de su fuente: se hace una copia con ZTest Always.
            if (materialTexto == null && texto.fontSharedMaterial != null)
            {
                materialTexto = new Material(texto.fontSharedMaterial);
                materialTexto.name = "HUDMinimapa_Texto_ZTestAlways";
                materialTexto.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            if (materialTexto != null) texto.fontSharedMaterial = materialTexto;
        }
        else
        {
            g.material = materialUI;
        }
    }

    private void CrearMaterial()
    {
        Shader s = Shader.Find("UI/Default");
        if (s == null) return; // Sin el shader se usa el material por defecto (las paredes podrían taparlo).
        materialUI = new Material(s);
        materialUI.name = "HUDMinimapa_ZTestAlways";
        materialUI.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
    }

    private void ConstruirCanvas()
    {
        GameObject goCanvas = new GameObject("HUD_MinimapaPisos");
        if (capaUI >= 0) goCanvas.layer = capaUI;
        canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 1000;
        canvas.enabled = false;

        rtCanvas = goCanvas.GetComponent<RectTransform>();
        rtCanvas.sizeDelta = tamanoCanvas;
        rtCanvas.pivot = new Vector2(0.5f, 0.5f);
        goCanvas.transform.localScale = Vector3.one * escala;

        // Marco (fondo claro) + fondo oscuro encima, 3 unidades más pequeño.
        CrearImagen("Marco", rtCanvas, colorMarco, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        CrearImagen("Fondo", rtCanvas, colorFondo, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));

        // ZonaMapa: cuadrada, abajo a la izquierda del panel.
        ZonaMapa = CrearZona("ZonaMapa", new Vector2(margen, margen), new Vector2(ladoMapa, ladoMapa));

        // ZonaBarra: vertical, a la derecha del mapa, misma altura.
        ZonaBarra = CrearZona("ZonaBarra", new Vector2(margen * 2f + ladoMapa, margen), new Vector2(anchoBarra, ladoMapa));
    }

    private RectTransform CrearZona(string nombre, Vector2 posicion, Vector2 tamano)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        if (capaUI >= 0) go.layer = capaUI;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(rtCanvas, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
        return rt;
    }

    private Image CrearImagen(string nombre, RectTransform padre, Color color,
                              Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        Image img = go.AddComponent<Image>();
        img.color = color;
        AplicarMaterial(img);
        return img;
    }

    private void IntentarPegarACamara()
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || visor.CamaraPrincipal == null || rtCanvas == null) return;

        Transform t = rtCanvas.transform;
        t.SetParent(visor.CamaraPrincipal.transform, false);
        t.localPosition = posicionLocal;
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one * escala;

        pegadoACamara = true;
        ActualizarVisibilidad(visor.ModoActual);
    }

    void OnValidate()
    {
        // Permite ajustar posición y escala desde el Inspector durante el Play.
        if (pegadoACamara && rtCanvas != null)
        {
            rtCanvas.transform.localPosition = posicionLocal;
            rtCanvas.transform.localScale = Vector3.one * escala;
        }
    }
}
