// GRUPO 3 – Integrante 5 (coordinador general): Minimapa
// ------------------------------------------------------------------------------------------------
// Funcionamiento:
//   1. Cámara ortográfica mirando hacia abajo (norte fijo: arriba del mapa = +Z) → RenderTexture
//      256x256. Sin AudioListener, sin sombras, sin postproceso, sin MSAA, sin capa UI y sin XR
//      (allowXRRendering = false, el equivalente URP de stereoTargetEye = None).
//   2. Encuadre = FloorTracker.AreaMapa (el mismo cuadrado que usa la flecha).
//   3. Altura sobre la losa = 2.4 m, o menos si el piso de arriba está más cerca
//      ((alturaSiguiente - AlturaPisoActual) - 0.35). farClipPlane = esa altura + 0.5 m:
//      así se ve el piso actual pero no el techo ni los pisos superiores.
//   4. Refresco ~10 veces por segundo: la cámara está deshabilitada y se habilita UN frame por
//      intervalo (URP la renderiza ese frame y en el siguiente Update se vuelve a deshabilitar).
//   5. RawImage dentro de HUDMinimapa.Instancia.ZonaMapa.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class MinimapaCamara : MonoBehaviour
{
    public RenderTexture Textura { get; private set; }

    [Tooltip("Resolución de la Render Texture (cuadrada).")]
    public int resolucion = 256;

    [Tooltip("Veces por segundo que se redibuja el minimapa.")]
    public float refrescosPorSegundo = 10f;

    [Tooltip("Altura máxima de la cámara sobre la losa del piso actual (m).")]
    public float alturaSobreLosa = 2.4f;

    [Tooltip("Distancia que se deja por debajo de la losa del piso superior (m).")]
    public float margenBajoPisoSuperior = 0.35f;

    [Tooltip("Profundidad extra que ve la cámara por debajo de la losa (m).")]
    public float extraBajoLosa = 0.5f;

    public Color colorFondo = new Color(0.08f, 0.09f, 0.11f, 1f);

    private Camera cam;
    private RawImage imagen;
    private float acumulado;
    private bool renderizandoEsteFrame;

    void OnEnable()
    {
        VisorEventos.OnModeloListo += AlCargarModelo;
        FloorTracker.OnPisoCambiado += AlCambiarPiso;
    }

    void OnDisable()
    {
        VisorEventos.OnModeloListo -= AlCargarModelo;
        FloorTracker.OnPisoCambiado -= AlCambiarPiso;
    }

    void Start()
    {
        CrearCamara();
        CrearImagen();
    }

    void Update()
    {
        if (imagen == null) CrearImagen();
        if (cam == null) return;

        // La cámara solo queda habilitada el frame en que se pidió un render.
        if (renderizandoEsteFrame)
        {
            cam.enabled = false;
            renderizandoEsteFrame = false;
        }

        acumulado += Time.deltaTime;
        float intervalo = refrescosPorSegundo > 0f ? 1f / refrescosPorSegundo : 0.1f;
        if (acumulado < intervalo) return;

        // Solo se redibuja cuando el minimapa se ve (Modo Peatón con modelo cargado).
        if (VisorEventos.ModoActual != ModoVisor.Peaton || FloorTracker.AreaMapa.width <= 0f) return;

        acumulado = 0f;
        cam.enabled = true;
        renderizandoEsteFrame = true;
    }

    void OnDestroy()
    {
        if (cam != null) Destroy(cam.gameObject);
        if (Textura != null)
        {
            Textura.Release();
            Destroy(Textura);
        }
    }

    private void AlCargarModelo(Transform contenedor)
    {
        CrearCamara();
        Reposicionar();
    }

    private void AlCambiarPiso(int piso)
    {
        CrearCamara();
        Reposicionar();
    }

    private void CrearCamara()
    {
        if (cam != null) return;

        Textura = new RenderTexture(resolucion, resolucion, 16, RenderTextureFormat.ARGB32);
        Textura.name = "Minimapa_RT";
        Textura.antiAliasing = 1;
        Textura.useMipMap = false;
        Textura.filterMode = FilterMode.Bilinear;
        Textura.wrapMode = TextureWrapMode.Clamp;
        Textura.Create();

        GameObject go = new GameObject("MinimapaCamara"); // en la raíz de la escena
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.orthographic = true;
        // En URP no se usa Camera.stereoTargetEye (avisa que solo vale en el renderer integrado):
        // el equivalente es allowXRRendering = false (más abajo), que evita que dibuje a los ojos.
        cam.targetTexture = Textura;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = colorFondo;
        cam.allowMSAA = false;
        cam.allowHDR = false;
        cam.useOcclusionCulling = false;
        cam.depth = -10f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = alturaSobreLosa + extraBajoLosa;

        int capaUI = LayerMask.NameToLayer("UI");
        cam.cullingMask = capaUI >= 0 ? ~(1 << capaUI) : ~0;

        UniversalAdditionalCameraData datos = cam.GetUniversalAdditionalCameraData();
        if (datos != null)
        {
            datos.allowXRRendering = false; // obligatorio en XR: solo dibuja en la RenderTexture
            datos.renderShadows = false;
            datos.renderPostProcessing = false;
            datos.requiresDepthOption = CameraOverrideOption.Off;
            datos.requiresColorOption = CameraOverrideOption.Off;
            datos.antialiasing = AntialiasingMode.None;
            datos.stopNaN = false;
            datos.dithering = false;
        }

        if (imagen != null) imagen.texture = Textura;
    }

    private void CrearImagen()
    {
        if (imagen != null || Textura == null) return;
        HUDMinimapa hud = HUDMinimapa.Instancia;
        if (hud == null || hud.ZonaMapa == null) return;

        GameObject go = new GameObject("Minimapa_Imagen", typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(hud.ZonaMapa, false);
        rt.SetAsFirstSibling(); // debajo de la flecha
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        imagen = go.AddComponent<RawImage>();
        imagen.texture = Textura;
        hud.AplicarMaterial(imagen);
    }

    /// <summary>Encuadra AreaMapa y coloca la cámara entre la losa actual y la del piso superior.</summary>
    private void Reposicionar()
    {
        if (cam == null) return;
        Rect area = FloorTracker.AreaMapa;
        if (area.width <= 0f) return;

        float losa = FloorTracker.AlturaPisoActual;
        float altura = alturaSobreLosa;

        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor != null)
        {
            IReadOnlyList<Vector3> niveles = visor.NivelesEdificio;
            int siguiente = FloorTracker.PisoActual + 1;
            if (niveles != null && siguiente < niveles.Count)
            {
                float losaSiguiente = niveles[siguiente].y - 0.12f;
                float limite = (losaSiguiente - losa) - margenBajoPisoSuperior;
                if (limite < altura) altura = limite;
            }
        }
        altura = Mathf.Max(altura, 0.5f); // por si los pisos detectados están demasiado juntos

        cam.transform.position = new Vector3(area.center.x, losa + altura, area.center.y);
        cam.orthographicSize = area.width * 0.5f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = altura + extraBajoLosa;

        acumulado = float.MaxValue; // redibujar en el próximo Update
    }
}
