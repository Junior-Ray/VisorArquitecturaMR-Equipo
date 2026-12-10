// GRUPO 3 – Integrante 4: Flecha del usuario sobre el minimapa
// ------------------------------------------------------------------------------------------------
// Funcionamiento:
//   1. Cuando HUDMinimapa.Instancia.ZonaMapa existe, crea una Image con forma de flecha (sprite
//      generado por código: relleno llamativo con borde oscuro) encima del RawImage del mapa.
//   2. Cada frame (es barato, sin asignaciones): anchoredPosition según FloorTracker.PosicionNormalizada
//      (0..1 dentro de AreaMapa → de la esquina inferior izquierda a la superior derecha de ZonaMapa).
//   3. Rotación en Z = -FloorTracker.Yaw (el mapa tiene el norte fijo: arriba = +Z).
// Sin capas nuevas (no se toca el TagManager). Además: responsable de las pruebas en la Quest.
// ------------------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UI;

public class MarcadorJugador : MonoBehaviour
{
    [Tooltip("Tamaño de la flecha en unidades del Canvas (ZonaMapa mide 256).")]
    public float tamano = 24f;

    public Color colorRelleno = new Color(1f, 0.82f, 0.1f, 1f);
    public Color colorBorde = new Color(0.08f, 0.08f, 0.1f, 1f);

    private const int ResolucionSprite = 64;
    private const float GrosorBorde = 5f;

    private RectTransform flecha;
    private RectTransform zona;
    private Texture2D textura;
    private Sprite sprite;

    void Update()
    {
        if (flecha == null)
        {
            if (!CrearFlecha()) return;
        }

        Vector2 tam = zona.rect.size;
        Vector2 p = FloorTracker.PosicionNormalizada;
        flecha.anchoredPosition = new Vector2(p.x * tam.x, p.y * tam.y);
        flecha.localEulerAngles = new Vector3(0f, 0f, -FloorTracker.Yaw);
    }

    void OnDestroy()
    {
        if (sprite != null) Destroy(sprite);
        if (textura != null) Destroy(textura);
    }

    private bool CrearFlecha()
    {
        HUDMinimapa hud = HUDMinimapa.Instancia;
        if (hud == null || hud.ZonaMapa == null) return false;
        zona = hud.ZonaMapa;

        if (sprite == null) sprite = GenerarSprite();

        GameObject go = new GameObject("Flecha_Usuario", typeof(RectTransform));
        flecha = (RectTransform)go.transform;
        flecha.SetParent(zona, false);
        flecha.SetAsLastSibling(); // encima del RawImage del minimapa
        flecha.anchorMin = Vector2.zero;
        flecha.anchorMax = Vector2.zero;
        flecha.pivot = new Vector2(0.5f, 0.5f);
        flecha.sizeDelta = new Vector2(tamano, tamano);

        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = Color.white;
        hud.AplicarMaterial(img);
        return true;
    }

    /// <summary>Dibuja una flecha que apunta hacia arriba (+Y del sprite) con borde oscuro.</summary>
    private Sprite GenerarSprite()
    {
        int r = ResolucionSprite;
        // Contorno de la flecha (punta arriba, muesca abajo), en píxeles.
        Vector2[] poli =
        {
            new Vector2(r * 0.50f, r * 0.95f),  // punta
            new Vector2(r * 0.88f, r * 0.08f),  // esquina derecha
            new Vector2(r * 0.50f, r * 0.30f),  // muesca
            new Vector2(r * 0.12f, r * 0.08f),  // esquina izquierda
        };

        textura = new Texture2D(r, r, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.filterMode = FilterMode.Bilinear;

        Color32[] pix = new Color32[r * r];
        Color32 transparente = new Color32(0, 0, 0, 0);
        for (int y = 0; y < r; y++)
        {
            for (int x = 0; x < r; x++)
            {
                Vector2 c = new Vector2(x + 0.5f, y + 0.5f);
                if (!DentroPoligono(c, poli))
                {
                    pix[y * r + x] = transparente;
                    continue;
                }
                float d = DistanciaBorde(c, poli);
                Color col = d < GrosorBorde ? colorBorde : colorRelleno;
                col.a *= Mathf.Clamp01(d + 0.5f); // suaviza el contorno exterior
                pix[y * r + x] = col;
            }
        }
        textura.SetPixels32(pix);
        textura.Apply(false, true); // libera la copia en CPU

        return Sprite.Create(textura, new Rect(0, 0, r, r), new Vector2(0.5f, 0.5f), 100f);
    }

    private static bool DentroPoligono(Vector2 p, Vector2[] poli)
    {
        bool dentro = false;
        for (int i = 0, j = poli.Length - 1; i < poli.Length; j = i++)
        {
            Vector2 a = poli[i], b = poli[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                dentro = !dentro;
        }
        return dentro;
    }

    private static float DistanciaBorde(Vector2 p, Vector2[] poli)
    {
        float min = float.MaxValue;
        for (int i = 0, j = poli.Length - 1; i < poli.Length; j = i++)
        {
            Vector2 a = poli[j], b = poli[i];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, a + ab * t);
            if (d < min) min = d;
        }
        return min;
    }
}
