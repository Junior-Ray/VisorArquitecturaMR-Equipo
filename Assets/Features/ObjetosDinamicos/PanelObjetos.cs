// GRUPO 2 – Integrante 5 (Coordinador): panel World Space de objetos
// ------------------------------------------------------------------------------------------------
// Lo agrega ObjetosDinamicos al crearse. Mismo patrón que el HUD del minimapa (Grupo 3), en espejo:
//   1. Canvas World Space hijo de CamaraPrincipal, abajo a la DERECHA (la izquierda es del minimapa).
//      Con gafas: posicionLocal fijo (ajustable en el Inspector). Sin gafas: se pega a la esquina
//      inferior derecha según el FOV y la proporción de la ventana.
//   2. Todo en la capa UI (la cámara del minimapa no lo dibuja) y con material ZTest Always
//      (las paredes cercanas no lo tapan).
//   3. Pestañas por categoría (Todas + las categorías que tienen objetos, en su orden), un botón por
//      objeto de la pestaña elegida (generados desde el catálogo; si no caben, flechas de página),
//      Girar, Deshacer, Borrar todo y Voz (solo si hay una IFuenteVoz disponible).
//      La pestaña también se cambia por voz o texto: «muestra cocina», «muestra todo».
//   4. Clic con raycast propio (el visor solo atiende colliders BTN_): cada botón tiene un hijo
//      G2_BTN_<accion>_col con BoxCollider trigger en la capa Ignore Raycast, que el raycast del
//      visor no ve y con el que el CharacterController no choca.
//        Con gafas: rayo = RayoPuntero, clic = gatillo derecho (flanco de subida).
//        Sin gafas: rayo = mouse, clic = botón izquierdo.
//   5. Visible solo en Peatón y Dron, y si el usuario no lo ocultó (tecla O / clic del stick izquierdo).
// Sin Find ni GetComponent por frame; sin asignaciones por frame.
// ------------------------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class PanelObjetos : MonoBehaviour
{
    [Header("Posición respecto a la cámara (ajustar probando en las gafas)")]
    public Vector3 posicionLocal = new Vector3(0.16f, -0.12f, 0.45f);
    public float escala = 0.0005f;

    [Tooltip("Sin gafas el panel se pega a la esquina inferior derecha según el FOV. Con gafas se usa posicionLocal.")]
    public bool anclarEsquinaSinGafas = true;

    [Tooltip("Separación del borde de la pantalla, como fracción de la media altura visible.")]
    public float margenEsquina = 0.04f;

    [Header("Distribución (unidades del Canvas)")]
    public int columnas = 4;
    public int objetosPorPagina = 8;
    public float anchoPanel = 416f;
    public float altoBoton = 44f;
    public float separacion = 8f;
    public float margen = 12f;
    public float tamanoLetra = 18f;
    public int columnasPestanas = 5;
    public float altoPestana = 30f;

    [Header("Colores")]
    public Color colorFondo = new Color(0.04f, 0.05f, 0.07f, 0.8f);
    public Color colorObjeto = new Color(0.16f, 0.33f, 0.56f, 1f);
    public Color colorAccion = new Color(0.27f, 0.29f, 0.33f, 1f);
    public Color colorBorrar = new Color(0.58f, 0.2f, 0.2f, 1f);
    public Color colorVoz = new Color(0.18f, 0.45f, 0.3f, 1f);
    public Color colorHover = new Color(0.95f, 0.72f, 0.2f, 1f);
    public Color colorPestana = new Color(0.17f, 0.19f, 0.23f, 1f);
    public Color colorPestanaActiva = new Color(0.3f, 0.52f, 0.8f, 1f);

    private class BotonG2
    {
        public Image fondo;
        public TextMeshProUGUI texto;
        public Color colorBase;
        public Action accion;
        public GameObject colisor;
    }

    private Canvas canvas;
    private RectTransform rtCanvas;
    private Camera camaraPadre;
    private bool pegadoACamara;
    private bool ocultoPorUsuario;
    private bool visible;
    private float esperaRevision;

    private Material materialUI;
    private Material materialTexto;
    private Sprite spriteRedondeado;
    private int capaUI;
    private int capaBotones;

    private readonly Dictionary<Collider, BotonG2> botonesPorCollider = new Dictionary<Collider, BotonG2>();
    private readonly List<BotonG2> botonesObjeto = new List<BotonG2>();
    private readonly RaycastHit[] impactos = new RaycastHit[8];
    private BotonG2 hover;
    private BotonG2 botonVoz;
    private TextMeshProUGUI textoPagina;
    private TextMeshProUGUI textoRespuesta;
    private int pagina;
    private string respuestaPendiente = "";

    // Pestañas: índice 0 = "Todas" (null); el resto, categorías con al menos un objeto.
    private readonly List<CategoriaObjeto> pestanas = new List<CategoriaObjeto>();
    private readonly List<BotonG2> botonesPestana = new List<BotonG2>();
    private int pestanaActual;
    private string categoriaActual = ""; // Se conserva al rearmar el panel.

    private bool gatilloPrevio;
    private bool stickPrevio;
    private bool vozEscuchandoPrevio;

    // ---------------------------------------------------------------------------------------------
    // Ciclo de vida
    // ---------------------------------------------------------------------------------------------

    void Awake()
    {
        capaUI = LayerMask.NameToLayer("UI");
        capaBotones = LayerMask.NameToLayer("Ignore Raycast");
        CrearMateriales();
    }

    void OnEnable() { VisorEventos.OnModoCambiado += AlCambiarModo; }
    void OnDisable() { VisorEventos.OnModoCambiado -= AlCambiarModo; }

    void Start()
    {
        // En Start (no en Awake) para que la voz ya se haya registrado en ObjetosDinamicos.
        ConstruirCanvas();
        IntentarPegarACamara();
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.OnCatalogoActualizado += Reconstruir;
    }

    void OnDestroy()
    {
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.OnCatalogoActualizado -= Reconstruir;
        if (rtCanvas != null) Destroy(rtCanvas.gameObject);
        if (materialUI != null) Destroy(materialUI);
        if (materialTexto != null) Destroy(materialTexto);
        if (spriteRedondeado != null)
        {
            Destroy(spriteRedondeado.texture);
            Destroy(spriteRedondeado);
        }
    }

    void Update()
    {
        // Cada 0.25 s: pegarse a la cámara si aún no lo está, mantener la esquina y el botón Voz.
        esperaRevision -= Time.deltaTime;
        if (esperaRevision <= 0f)
        {
            esperaRevision = 0.25f;
            if (!pegadoACamara) IntentarPegarACamara();
            else ColocarPanel();
            ActualizarBotonVoz();
        }

        LeerMostrarOcultar();
        if (visible) ProcesarPuntero();
    }

    void OnValidate()
    {
        // Permite ajustar posición y escala desde el Inspector durante el Play.
        if (pegadoACamara) ColocarPanel();
    }

    // ---------------------------------------------------------------------------------------------
    // API para ObjetosDinamicos
    // ---------------------------------------------------------------------------------------------

    /// <summary>Muestra un texto en la línea de respuesta del panel.</summary>
    public void MostrarRespuesta(string mensaje)
    {
        respuestaPendiente = mensaje ?? "";
        if (textoRespuesta != null && textoRespuesta.text != respuestaPendiente) textoRespuesta.text = respuestaPendiente;
    }

    // ---------------------------------------------------------------------------------------------
    // Visibilidad y posición
    // ---------------------------------------------------------------------------------------------

    private void AlCambiarModo(ModoVisor modo) { ActualizarVisibilidad(); }

    private void ActualizarVisibilidad()
    {
        ModoVisor modo = VisorEventos.ModoActual;
        bool nuevo = pegadoACamara && !ocultoPorUsuario && (modo == ModoVisor.Peaton || modo == ModoVisor.Dron);
        if (nuevo == visible && canvas != null && canvas.enabled == nuevo) return;
        visible = nuevo;
        if (canvas != null) canvas.enabled = visible;
        // Los colliders no se apagan con el Canvas: se activan/desactivan aparte.
        foreach (BotonG2 b in botonesPorCollider.Values) b.colisor.SetActive(visible && b.fondo.gameObject.activeSelf);
        if (!visible) QuitarHover();
    }

    private void LeerMostrarOcultar()
    {
        bool alternar = Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame;

        UnityEngine.XR.InputDevice izq = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
        if (izq.isValid && izq.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool stick))
        {
            if (stick && !stickPrevio) alternar = true;
            stickPrevio = stick;
        }

        if (!alternar) return;
        ocultoPorUsuario = !ocultoPorUsuario;
        ActualizarVisibilidad();
    }

    private void IntentarPegarACamara()
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || visor.CamaraPrincipal == null || rtCanvas == null) return;

        camaraPadre = visor.CamaraPrincipal;
        Transform t = rtCanvas.transform;
        t.SetParent(camaraPadre.transform, false);
        t.localRotation = Quaternion.identity;

        pegadoACamara = true;
        ColocarPanel();
        ActualizarVisibilidad();
    }

    /// <summary>Con gafas: posicionLocal. Sin gafas: esquina inferior derecha según FOV y proporción.</summary>
    private void ColocarPanel()
    {
        if (rtCanvas == null || camaraPadre == null) return;

        Vector3 pos = posicionLocal;
        if (anclarEsquinaSinGafas && !UnityEngine.XR.XRSettings.isDeviceActive)
        {
            float d = posicionLocal.z;
            float medioAlto = d * Mathf.Tan(camaraPadre.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float medioAncho = medioAlto * camaraPadre.aspect;
            float m = medioAlto * margenEsquina;
            Vector2 tamanoMundo = rtCanvas.sizeDelta * escala;
            pos = new Vector3(medioAncho - m - tamanoMundo.x * 0.5f,
                              -medioAlto + m + tamanoMundo.y * 0.5f,
                              d);
        }

        Transform t = rtCanvas.transform;
        if (t.localPosition != pos) t.localPosition = pos;
        t.localScale = Vector3.one * escala;
    }

    // ---------------------------------------------------------------------------------------------
    // Puntero y clic
    // ---------------------------------------------------------------------------------------------

    private void ProcesarPuntero()
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        if (visor == null || camaraPadre == null) return;

        Ray rayo;
        bool clic;
        if (UnityEngine.XR.XRSettings.isDeviceActive)
        {
            rayo = visor.RayoPuntero;
            UnityEngine.XR.InputDevice der = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            bool gatillo = false;
            if (der.isValid) der.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out gatillo);
            clic = gatillo && !gatilloPrevio;
            gatilloPrevio = gatillo;
        }
        else
        {
            if (Mouse.current == null) return;
            rayo = camaraPadre.ScreenPointToRay(Mouse.current.position.ReadValue());
            clic = Mouse.current.leftButton.wasPressedThisFrame;
        }

        // El panel se mueve con la cámara: hay que sincronizar sus colliders antes del raycast.
        Physics.SyncTransforms();
        int n = Physics.RaycastNonAlloc(rayo, impactos, 5f, 1 << capaBotones, QueryTriggerInteraction.Collide);
        BotonG2 sobre = null;
        float menor = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (impactos[i].distance < menor && botonesPorCollider.TryGetValue(impactos[i].collider, out BotonG2 b))
            {
                menor = impactos[i].distance;
                sobre = b;
            }
        }

        if (sobre != hover)
        {
            QuitarHover();
            hover = sobre;
            if (hover != null) hover.fondo.color = colorHover;
        }

        if (clic && sobre != null && sobre.accion != null) sobre.accion();
    }

    private void QuitarHover()
    {
        if (hover != null) hover.fondo.color = hover.colorBase;
        hover = null;
    }

    // ---------------------------------------------------------------------------------------------
    // Acciones
    // ---------------------------------------------------------------------------------------------

    private static void Ejecutar(string comando)
    {
        if (ObjetosDinamicos.Instancia != null) ObjetosDinamicos.Instancia.EjecutarTexto(comando);
    }

    private static IFuenteVoz FuenteVoz => ObjetosDinamicos.Instancia != null ? ObjetosDinamicos.Instancia.FuenteVoz : null;

    private void AlternarVoz()
    {
        IFuenteVoz voz = FuenteVoz;
        if (voz != null) voz.Alternar();
        ActualizarBotonVoz();
    }

    private void ActualizarBotonVoz()
    {
        if (botonVoz == null) return;
        IFuenteVoz voz = FuenteVoz;
        bool escuchando = voz != null && voz.Escuchando;
        if (escuchando == vozEscuchandoPrevio) return;
        vozEscuchandoPrevio = escuchando;
        botonVoz.texto.text = escuchando ? "Detener" : "Voz";
    }

    private static CatalogoObjetos Catalogo => ObjetosDinamicos.Instancia != null ? ObjetosDinamicos.Instancia.Catalogo : null;

    /// <summary>Objetos colocables, agrupados por el orden de su categoría. idCategoria null = todos.</summary>
    private List<EntradaObjeto> EntradasValidas(string idCategoria = null)
    {
        List<EntradaObjeto> lista = new List<EntradaObjeto>();
        CatalogoObjetos cat = Catalogo;
        if (cat == null) return lista;
        foreach (EntradaObjeto e in cat.entradas)
        {
            if (e == null || string.IsNullOrEmpty(e.id) || !e.TieneModelo) continue;
            if (idCategoria != null && cat.CategoriaDe(e).id != idCategoria) continue;
            lista.Add(e);
        }
        // Orden estable: por categoría y, dentro de ella, como en el catálogo.
        List<EntradaObjeto> ordenada = new List<EntradaObjeto>(lista);
        ordenada.Sort((a, b) =>
        {
            int c = cat.CategoriaDe(a).orden.CompareTo(cat.CategoriaDe(b).orden);
            return c != 0 ? c : lista.IndexOf(a).CompareTo(lista.IndexOf(b));
        });
        return ordenada;
    }

    /// <summary>"Todas" + las categorías que tienen objetos, por orden.</summary>
    private void CalcularPestanas()
    {
        pestanas.Clear();
        pestanas.Add(null);
        CatalogoObjetos cat = Catalogo;
        if (cat == null) return;
        foreach (EntradaObjeto e in EntradasValidas())
        {
            CategoriaObjeto c = cat.CategoriaDe(e);
            // EntradasValidas ya viene ordenada por categoría: las pestañas salen en orden.
            if (pestanas.Find(x => x != null && x.id == c.id) == null) pestanas.Add(c);
        }
    }

    /// <summary>Cambia de pestaña por id de categoría ("" = todas). Devuelve su nombre, o "" si no existe.</summary>
    public string MostrarCategoria(string idCategoria)
    {
        int i = string.IsNullOrEmpty(idCategoria) ? 0 : pestanas.FindIndex(x => x != null && x.id == idCategoria);
        if (i < 0) return "";
        SeleccionarPestana(i);
        return i == 0 ? "Todas" : pestanas[i].NombreVisible;
    }

    private void SeleccionarPestana(int i)
    {
        pestanaActual = Mathf.Clamp(i, 0, Mathf.Max(0, pestanas.Count - 1));
        categoriaActual = pestanaActual == 0 || pestanas.Count == 0 ? "" : pestanas[pestanaActual].id;
        for (int k = 0; k < botonesPestana.Count; k++)
        {
            BotonG2 b = botonesPestana[k];
            b.colorBase = k == pestanaActual ? colorPestanaActiva : colorPestana;
            if (b != hover) b.fondo.color = b.colorBase;
        }
        MostrarPagina(0);
    }

    private void MostrarPagina(int nueva)
    {
        List<EntradaObjeto> entradas = EntradasValidas(pestanaActual == 0 ? null : categoriaActual);
        int paginas = Mathf.Max(1, Mathf.CeilToInt(entradas.Count / (float)objetosPorPagina));
        pagina = (nueva % paginas + paginas) % paginas;

        for (int i = 0; i < botonesObjeto.Count; i++)
        {
            BotonG2 b = botonesObjeto[i];
            int indice = pagina * objetosPorPagina + i;
            bool hay = indice < entradas.Count;
            b.fondo.gameObject.SetActive(hay);
            b.colisor.SetActive(hay && visible);
            if (!hay) { b.accion = null; continue; }

            EntradaObjeto e = entradas[indice];
            string comando = "colocar " + e.id;
            b.texto.text = e.NombreVisible;
            b.accion = () => Ejecutar(comando);
            b.colisor.name = "G2_BTN_Colocar_" + e.id + "_col";
        }
        if (textoPagina != null) textoPagina.text = (pagina + 1) + " / " + paginas;
        QuitarHover();
    }

    // ---------------------------------------------------------------------------------------------
    // Construcción
    // ---------------------------------------------------------------------------------------------

    /// <summary>Vuelve a armar el panel (por ejemplo, cuando llegan objetos del catálogo remoto).</summary>
    private void Reconstruir()
    {
        QuitarHover();
        if (rtCanvas != null) Destroy(rtCanvas.gameObject);
        rtCanvas = null;
        canvas = null;
        botonesPorCollider.Clear();
        botonesObjeto.Clear();
        botonesPestana.Clear();
        botonVoz = null;
        textoPagina = null;
        textoRespuesta = null;
        vozEscuchandoPrevio = false;
        pegadoACamara = false;
        visible = false;
        ConstruirCanvas();
        IntentarPegarACamara();
    }

    private void ConstruirCanvas()
    {
        List<EntradaObjeto> entradas = EntradasValidas();
        CalcularPestanas();
        bool conPestanas = pestanas.Count > 2; // "Todas" + una sola categoría no aporta.
        int filasPestanas = conPestanas ? Mathf.CeilToInt(pestanas.Count / (float)columnasPestanas) : 0;
        bool conPaginas = entradas.Count > objetosPorPagina;
        int ranuras = Mathf.Min(entradas.Count, objetosPorPagina);
        int filasObjetos = Mathf.CeilToInt(ranuras / (float)columnas);
        bool conVoz = FuenteVoz != null && FuenteVoz.Disponible;
        int columnasAccion = conVoz ? 4 : 3;

        const float altoTitulo = 30f;
        const float altoPaginas = 32f;
        const float altoRespuesta = 48f;
        float alto = margen + altoTitulo + separacion
                   + filasPestanas * (altoPestana + separacion)
                   + filasObjetos * (altoBoton + separacion)
                   + (conPaginas ? altoPaginas + separacion : 0f)
                   + altoBoton + separacion
                   + altoRespuesta + margen;

        GameObject goCanvas = new GameObject("G2_PanelObjetos");
        if (capaUI >= 0) goCanvas.layer = capaUI;
        canvas = goCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 1000;
        canvas.enabled = false;

        rtCanvas = goCanvas.GetComponent<RectTransform>();
        rtCanvas.sizeDelta = new Vector2(anchoPanel, alto);
        rtCanvas.pivot = new Vector2(0.5f, 0.5f);
        goCanvas.transform.localScale = Vector3.one * escala;

        Image fondo = CrearRect("Fondo", rtCanvas, 0f, 0f, anchoPanel, alto).gameObject.AddComponent<Image>();
        fondo.sprite = spriteRedondeado;
        fondo.type = Image.Type.Sliced;
        fondo.color = colorFondo;
        AplicarMaterial(fondo);

        float y = margen;
        float anchoUtil = anchoPanel - margen * 2f;
        CrearTexto("Titulo", rtCanvas, margen, y, anchoUtil, altoTitulo, "Objetos", 22f, FontStyles.Bold, TextAlignmentOptions.Left);
        y += altoTitulo + separacion;

        // Pestañas por categoría.
        if (conPestanas)
        {
            float anchoPest = (anchoUtil - separacion * (columnasPestanas - 1)) / columnasPestanas;
            for (int i = 0; i < pestanas.Count; i++)
            {
                int indice = i;
                int col = i % columnasPestanas;
                int fila = i / columnasPestanas;
                string nombre = pestanas[i] == null ? "Todas" : pestanas[i].NombreVisible;
                string id = pestanas[i] == null ? "Todas" : pestanas[i].id;
                BotonG2 b = CrearBoton("Pestana_" + id, nombre,
                                       margen + col * (anchoPest + separacion), y + fila * (altoPestana + separacion),
                                       anchoPest, altoPestana, colorPestana, () => SeleccionarPestana(indice));
                b.texto.fontSizeMax = 15f;
                botonesPestana.Add(b);
            }
            y += filasPestanas * (altoPestana + separacion);
        }

        // Rejilla de objetos (ranuras reutilizables entre páginas).
        float anchoObj = (anchoUtil - separacion * (columnas - 1)) / columnas;
        for (int i = 0; i < ranuras; i++)
        {
            int col = i % columnas;
            int fila = i / columnas;
            BotonG2 b = CrearBoton("Objeto" + (i + 1), "",
                                   margen + col * (anchoObj + separacion), y + fila * (altoBoton + separacion),
                                   anchoObj, altoBoton, colorObjeto, null);
            botonesObjeto.Add(b);
        }
        y += filasObjetos * (altoBoton + separacion);

        if (conPaginas)
        {
            CrearBoton("PaginaAnterior", "<", margen, y, 60f, altoPaginas, colorAccion, () => MostrarPagina(pagina - 1));
            CrearBoton("PaginaSiguiente", ">", margen + anchoUtil - 60f, y, 60f, altoPaginas, colorAccion, () => MostrarPagina(pagina + 1));
            textoPagina = CrearTexto("TextoPagina", rtCanvas, margen + 60f, y, anchoUtil - 120f, altoPaginas, "", 16f,
                                     FontStyles.Normal, TextAlignmentOptions.Center);
            y += altoPaginas + separacion;
        }

        // Acciones.
        float anchoAcc = (anchoUtil - separacion * (columnasAccion - 1)) / columnasAccion;
        float x = margen;
        CrearBoton("Girar", "Girar", x, y, anchoAcc, altoBoton, colorAccion, () => Ejecutar("girar"));
        x += anchoAcc + separacion;
        CrearBoton("Deshacer", "Deshacer", x, y, anchoAcc, altoBoton, colorAccion, () => Ejecutar("deshacer"));
        x += anchoAcc + separacion;
        CrearBoton("BorrarTodo", "Borrar todo", x, y, anchoAcc, altoBoton, colorBorrar, () => Ejecutar("borrar todo"));
        if (conVoz)
        {
            x += anchoAcc + separacion;
            botonVoz = CrearBoton("Voz", "Voz", x, y, anchoAcc, altoBoton, colorVoz, AlternarVoz);
        }
        y += altoBoton + separacion;

        string inicial = string.IsNullOrEmpty(respuestaPendiente)
            ? (entradas.Count > 0 ? "Apunta al piso y elige un objeto." : "Falta el catálogo de objetos.")
            : respuestaPendiente;
        textoRespuesta = CrearTexto("Respuesta", rtCanvas, margen, y, anchoUtil, altoRespuesta, inicial, 16f,
                                    FontStyles.Normal, TextAlignmentOptions.TopLeft);
        textoRespuesta.color = new Color(0.85f, 0.9f, 0.95f, 1f);

        // Vuelve a la pestaña que estaba elegida (si sigue existiendo).
        int previa = string.IsNullOrEmpty(categoriaActual) ? 0 : pestanas.FindIndex(x => x != null && x.id == categoriaActual);
        SeleccionarPestana(previa < 0 ? 0 : previa);
    }

    /// <summary>RectTransform medido desde la esquina superior izquierda del padre (y hacia abajo).</summary>
    private RectTransform CrearRect(string nombre, RectTransform padre, float x, float y, float ancho, float alto)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        if (capaUI >= 0) go.layer = capaUI;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(ancho, alto);
        return rt;
    }

    private TextMeshProUGUI CrearTexto(string nombre, RectTransform padre, float x, float y, float ancho, float alto,
                                       string texto, float tamano, FontStyles estilo, TextAlignmentOptions alineacion)
    {
        RectTransform rt = CrearRect(nombre, padre, x, y, ancho, alto);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.fontStyle = estilo;
        tmp.alignment = alineacion;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate; // LiberationSans no tiene el carácter de elipsis.
        AplicarMaterial(tmp);
        return tmp;
    }

    private BotonG2 CrearBoton(string accion, string etiqueta, float x, float y, float ancho, float alto, Color color, Action alPulsar)
    {
        RectTransform rt = CrearRect("G2_" + accion, rtCanvas, x, y, ancho, alto);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = spriteRedondeado;
        img.type = Image.Type.Sliced;
        img.color = color;
        AplicarMaterial(img);

        TextMeshProUGUI tmp = CrearTexto("Texto", rt, 4f, 2f, ancho - 8f, alto - 4f, etiqueta, tamanoLetra,
                                         FontStyles.Bold, TextAlignmentOptions.Center);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        // Nombres largos ("Refrigeradora", "Iluminación") se achican en lugar de cortarse.
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 10f;
        tmp.fontSizeMax = tamanoLetra;

        // Collider en un hijo propio: capa Ignore Raycast (el visor no lo ve) y trigger (no estorba al jugador).
        GameObject col = new GameObject("G2_BTN_" + accion + "_col");
        if (capaBotones >= 0) col.layer = capaBotones;
        col.transform.SetParent(rt, false);
        col.transform.localPosition = new Vector3(ancho * 0.5f, -alto * 0.5f, 0f);
        BoxCollider box = col.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(ancho, alto, 10f);
        col.SetActive(false);

        BotonG2 b = new BotonG2 { fondo = img, texto = tmp, colorBase = color, accion = alPulsar, colisor = col };
        botonesPorCollider.Add(box, b);
        return b;
    }

    // ---------------------------------------------------------------------------------------------
    // Materiales (ZTest Always + capa UI), igual que el HUD del minimapa
    // ---------------------------------------------------------------------------------------------

    private void CrearMateriales()
    {
        Shader s = Shader.Find("UI/Default");
        if (s != null)
        {
            materialUI = new Material(s);
            materialUI.name = "G2_Panel_ZTestAlways";
            materialUI.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
        }
        spriteRedondeado = CrearSpriteRedondeado(64, 14);
    }

    private void AplicarMaterial(Graphic g)
    {
        g.raycastTarget = false;
        if (capaUI >= 0) g.gameObject.layer = capaUI;

        if (g is TMP_Text texto)
        {
            // TextMeshPro usa el material de su fuente: se hace una copia con ZTest Always.
            if (materialTexto == null && texto.fontSharedMaterial != null)
            {
                materialTexto = new Material(texto.fontSharedMaterial);
                materialTexto.name = "G2_Panel_Texto_ZTestAlways";
                materialTexto.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            if (materialTexto != null) texto.fontSharedMaterial = materialTexto;
        }
        else if (materialUI != null)
        {
            g.material = materialUI;
        }
    }

    /// <summary>Textura blanca con esquinas redondeadas para Image.Type.Sliced.</summary>
    private static Sprite CrearSpriteRedondeado(int lado, int radio)
    {
        Texture2D tex = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[lado * lado];
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radio, lado - radio);
                float cy = Mathf.Clamp(y + 0.5f, radio, lado - radio);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(radio - d + 0.5f) * 255f);
                px[y * lado + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(radio, radio, radio, radio));
    }
}
