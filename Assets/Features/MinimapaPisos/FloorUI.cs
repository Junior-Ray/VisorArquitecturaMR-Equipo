// GRUPO 3 – Integrante 2: Barra dinámica de pisos
// ------------------------------------------------------------------------------------------------
// CONTRATO: Construir(total) crea N segmentos por código dentro de HUDMinimapa.Instancia.ZonaBarra;
//           Resaltar(piso) marca el actual. Escucha los eventos de FloorTracker.
// Si ZonaBarra aún no existe, guarda el total y construye en cuanto aparezca.
// Los segmentos van de abajo (1 = planta baja) hacia arriba y se reparten la altura de ZonaBarra.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FloorUI : MonoBehaviour
{
    [Header("Tamaño de los segmentos (unidades del Canvas)")]
    public float separacion = 4f;
    public float anchoNormal = 40f;
    public float anchoResaltado = 52f;

    [Header("Colores")]
    public Color colorNormal = new Color(0.32f, 0.36f, 0.42f, 0.75f);
    public Color colorResaltado = new Color(0.15f, 0.72f, 1f, 0.95f);
    public Color colorTextoNormal = new Color(0.78f, 0.8f, 0.84f, 0.85f);
    public Color colorTextoResaltado = Color.white;

    private struct Segmento
    {
        public RectTransform rt;
        public Image fondo;
        public TextMeshProUGUI texto;
    }

    private readonly List<Segmento> segmentos = new List<Segmento>();
    private int totalPendiente = -1;
    private int pisoResaltado;

    void OnEnable()
    {
        FloorTracker.OnPisosDetectados += Construir;
        FloorTracker.OnPisoCambiado += Resaltar;
    }

    void OnDisable()
    {
        FloorTracker.OnPisosDetectados -= Construir;
        FloorTracker.OnPisoCambiado -= Resaltar;
    }

    void Update()
    {
        // Solo trabaja mientras haya una construcción pendiente (ZonaBarra aún no existía).
        if (totalPendiente > 0 && ObtenerZona() != null) Construir(totalPendiente);
    }

    /// <summary>Borra los segmentos anteriores y crea uno por piso, de abajo hacia arriba, con su número.</summary>
    public void Construir(int totalPisos)
    {
        RectTransform zona = ObtenerZona();
        if (zona == null)
        {
            totalPendiente = totalPisos;
            return;
        }
        totalPendiente = -1;

        for (int i = 0; i < segmentos.Count; i++)
        {
            if (segmentos[i].rt != null) Destroy(segmentos[i].rt.gameObject);
        }
        segmentos.Clear();

        int n = Mathf.Max(1, totalPisos);
        float altoZona = zona.rect.height;
        float alto = (altoZona - separacion * (n - 1)) / n;
        if (alto < 4f) alto = 4f;
        float tamanoFuente = Mathf.Clamp(alto * 0.55f, 12f, 30f);

        for (int i = 0; i < n; i++)
        {
            GameObject go = new GameObject("Piso_" + (i + 1), typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(zona, false);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(anchoNormal, alto);
            rt.anchoredPosition = new Vector2(0f, i * (alto + separacion));

            Image fondo = go.AddComponent<Image>();
            fondo.color = colorNormal;
            HUDMinimapa.Instancia.AplicarMaterial(fondo);

            GameObject goTexto = new GameObject("Numero", typeof(RectTransform));
            RectTransform rtTexto = (RectTransform)goTexto.transform;
            rtTexto.SetParent(rt, false);
            rtTexto.anchorMin = Vector2.zero;
            rtTexto.anchorMax = Vector2.one;
            rtTexto.offsetMin = Vector2.zero;
            rtTexto.offsetMax = Vector2.zero;

            TextMeshProUGUI texto = goTexto.AddComponent<TextMeshProUGUI>();
            texto.text = (i + 1).ToString();
            texto.fontSize = tamanoFuente;
            texto.fontStyle = FontStyles.Bold;
            texto.alignment = TextAlignmentOptions.Center;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.color = colorTextoNormal;
            HUDMinimapa.Instancia.AplicarMaterial(texto);

            segmentos.Add(new Segmento { rt = rt, fondo = fondo, texto = texto });
        }

        // Mantener el piso actual resaltado tras reconstruir.
        Resaltar(FloorTracker.PisoActual);
    }

    /// <summary>Resalta el segmento del piso indicado (0 = planta baja).</summary>
    public void Resaltar(int piso)
    {
        pisoResaltado = piso;
        for (int i = 0; i < segmentos.Count; i++)
        {
            Segmento s = segmentos[i];
            if (s.rt == null) continue;
            bool actual = i == pisoResaltado;
            s.fondo.color = actual ? colorResaltado : colorNormal;
            s.texto.color = actual ? colorTextoResaltado : colorTextoNormal;
            s.rt.sizeDelta = new Vector2(actual ? anchoResaltado : anchoNormal, s.rt.sizeDelta.y);
        }
    }

    private static RectTransform ObtenerZona()
    {
        return HUDMinimapa.Instancia != null ? HUDMinimapa.Instancia.ZonaBarra : null;
    }
}
