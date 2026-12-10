// GRUPO 1 – Integrante 1: Generador del catálogo de personas de prueba
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 1 → Generar catálogo de prueba
// Modo batch: -executeMethod GeneradorCatalogoPersonas.Generar
//
// Crea 5 figuras estilo "maqueta de arquitectura" (estáticas, low-poly), cada una como UNA sola
// malla guardada en Resources/PersonasMaqueta/Mallas/, con 1 de 3 materiales compartidos.
//  - Adultos ~1.70 m, niño ~1.20 m. Pivote en los pies, mirando a +Z.
//  - Sin esferas ni cápsulas de Unity: prismas de pocos lados y una esfera de 48 triángulos.
//  - Sin colliders y sin sombras.
// Se puede ejecutar varias veces: reutiliza las mallas, materiales, prefabs y el asset existentes.
// Las figuras son PROVISIONALES: se pueden reemplazar por modelos CC0 en CatalogoPersonas.asset
// sin tocar el código.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class GeneradorCatalogoPersonas
{
    private const string RutaBase = "Assets/Features/PersonasMaqueta/Resources/PersonasMaqueta";
    private const string RutaMallas = RutaBase + "/Mallas";
    private const string RutaMateriales = RutaBase + "/Materiales";
    private const string RutaPrefabs = RutaBase + "/Prefabs";
    private const string RutaCatalogo = RutaBase + "/CatalogoPersonas.asset";

    private enum Pose { DePie1, DePie2, Caminando1, Caminando2 }

    private struct Figura
    {
        public string nombre;
        public Pose pose;
        public float altura;
        public float factorCabeza;
        public string material;
    }

    private static readonly Figura[] Figuras =
    {
        new Figura { nombre = "persona_de_pie_1",     pose = Pose.DePie1,     altura = 1.70f, factorCabeza = 1f,   material = "Persona_Claro" },
        new Figura { nombre = "persona_de_pie_2",     pose = Pose.DePie2,     altura = 1.70f, factorCabeza = 1f,   material = "Persona_Acento" },
        new Figura { nombre = "persona_caminando_1",  pose = Pose.Caminando1, altura = 1.70f, factorCabeza = 1f,   material = "Persona_Gris" },
        new Figura { nombre = "persona_caminando_2",  pose = Pose.Caminando2, altura = 1.70f, factorCabeza = 1f,   material = "Persona_Claro" },
        new Figura { nombre = "persona_nino",         pose = Pose.DePie1,     altura = 1.20f, factorCabeza = 1.3f, material = "Persona_Acento" },
    };

    [MenuItem("Visor/Grupo 1/Generar catálogo de prueba")]
    private static void GenerarDesdeMenu() { Generar(); }

    public static void Generar()
    {
        CrearCarpeta(RutaMallas);
        CrearCarpeta(RutaMateriales);
        CrearCarpeta(RutaPrefabs);

        // Materiales compartidos: tonos claros de maqueta + un acento.
        var materiales = new Dictionary<string, Material>
        {
            { "Persona_Claro",  ObtenerMaterial("Persona_Claro",  new Color(0.93f, 0.91f, 0.87f)) },
            { "Persona_Gris",   ObtenerMaterial("Persona_Gris",   new Color(0.64f, 0.65f, 0.67f)) },
            { "Persona_Acento", ObtenerMaterial("Persona_Acento", new Color(0.84f, 0.47f, 0.35f)) },
        };

        var prefabs = new List<GameObject>();
        var tabla = new StringBuilder("[G1 Personas] Catálogo generado (triángulos por figura):\n");
        int total = 0;

        foreach (Figura f in Figuras)
        {
            Mesh malla = GuardarMalla(f.nombre, ConstruirMalla(f));
            prefabs.Add(GuardarPrefab(f.nombre, malla, materiales[f.material]));

            int tris = (int)(malla.GetIndexCount(0) / 3);
            total += tris;
            tabla.AppendLine($"  {f.nombre,-22} {tris,4} tris   alto {malla.bounds.size.y:0.00} m   {f.material}");
        }

        CatalogoPersonas catalogo = AssetDatabase.LoadAssetAtPath<CatalogoPersonas>(RutaCatalogo);
        if (catalogo == null)
        {
            catalogo = ScriptableObject.CreateInstance<CatalogoPersonas>();
            AssetDatabase.CreateAsset(catalogo, RutaCatalogo);
        }
        catalogo.prefabs = prefabs.ToArray();
        EditorUtility.SetDirty(catalogo);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        tabla.Append($"  Total de las 5 figuras: {total} tris · materiales compartidos: {materiales.Count}");
        Debug.Log(tabla.ToString());
    }

    // =============================================================================================
    // Figuras
    // =============================================================================================

    private static Mesh ConstruirMalla(Figura f)
    {
        var c = new ConstructorMalla();
        float s = f.altura / 1.70f;               // todo se diseña para 1.70 m y se escala
        float rCabeza = 0.11f * s * f.factorCabeza;
        Vector3 P(float x, float y, float z) => new Vector3(x, y, z) * s;

        // Pose: posiciones de pies y manos (el resto es común).
        Vector3 pieI = P(-0.10f, 0.08f, 0f), pieD = P(0.10f, 0.08f, 0f);
        Vector3 manoI = P(-0.25f, 0.80f, 0f), manoD = P(0.25f, 0.80f, 0f);
        Vector3? codoI = null, codoD = null;
        bool maleta = false;

        switch (f.pose)
        {
            case Pose.DePie2: // mirando el celular, la otra mano en el bolsillo
                pieI = P(-0.13f, 0.08f, 0.02f); pieD = P(0.09f, 0.08f, -0.03f);
                codoD = P(0.24f, 1.12f, 0.06f); manoD = P(0.10f, 1.24f, 0.26f);
                codoI = P(-0.25f, 1.10f, -0.03f); manoI = P(-0.17f, 0.92f, 0.05f);
                break;
            case Pose.Caminando1: // pierna izquierda adelante, brazos opuestos
                pieI = P(-0.10f, 0.08f, 0.26f); pieD = P(0.10f, 0.11f, -0.24f);
                manoI = P(-0.24f, 0.84f, -0.18f); manoD = P(0.24f, 0.84f, 0.18f);
                break;
            case Pose.Caminando2: // pierna derecha adelante, con maletín en la mano derecha
                pieI = P(-0.10f, 0.11f, -0.24f); pieD = P(0.10f, 0.08f, 0.26f);
                manoI = P(-0.24f, 0.84f, 0.18f); manoD = P(0.25f, 0.80f, -0.06f);
                maleta = true;
                break;
        }

        // Piernas y pies
        c.Segmento(P(-0.09f, 0.92f, 0f), pieI, 0.065f * s, 0.065f * s, 0.05f * s, 0.05f * s, 6);
        c.Segmento(P(0.09f, 0.92f, 0f), pieD, 0.065f * s, 0.065f * s, 0.05f * s, 0.05f * s, 6);
        c.Caja(new Vector3(pieI.x, pieI.y - 0.04f * s, pieI.z + 0.05f * s), new Vector3(0.09f, 0.08f, 0.22f) * s);
        c.Caja(new Vector3(pieD.x, pieD.y - 0.04f * s, pieD.z + 0.05f * s), new Vector3(0.09f, 0.08f, 0.22f) * s);

        // Torso (elíptico, más ancho en los hombros), cuello y cabeza
        c.Segmento(P(0f, 0.86f, 0f), P(0f, 1.44f, 0f), 0.15f * s, 0.10f * s, 0.19f * s, 0.11f * s, 8);
        float yCabeza = f.altura - rCabeza;
        c.Segmento(P(0f, 1.42f, 0f), new Vector3(0f, yCabeza - rCabeza * 0.6f, 0f), 0.045f * s, 0.045f * s, 0.045f * s, 0.045f * s, 6);
        c.Esfera(new Vector3(0f, yCabeza, 0f), rCabeza, 8, 4);

        // Brazos (con codo opcional)
        Brazo(c, P(-0.21f, 1.40f, 0f), codoI, manoI, s);
        Brazo(c, P(0.21f, 1.40f, 0f), codoD, manoD, s);

        if (maleta) c.Caja(manoD + P(0f, -0.14f, 0f), new Vector3(0.10f, 0.28f, 0.36f) * s);

        Mesh m = c.CrearMalla();
        m.name = f.nombre;
        return m;
    }

    private static void Brazo(ConstructorMalla c, Vector3 hombro, Vector3? codo, Vector3 mano, float s)
    {
        float r1 = 0.045f * s, r2 = 0.038f * s;
        if (codo.HasValue)
        {
            c.Segmento(hombro, codo.Value, r1, r1, r2, r2, 6);
            c.Segmento(codo.Value, mano, r2, r2, r2, r2, 6);
        }
        else
        {
            c.Segmento(hombro, mano, r1, r1, r2, r2, 6);
        }
    }

    /// <summary>Arma mallas convexas por piezas, con caras planas (vértices no compartidos).</summary>
    private class ConstructorMalla
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> indices = new List<int>();

        /// <summary>Triángulo orientado hacia afuera respecto al centro de la pieza (que es convexa).</summary>
        private void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 centro)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, (a + b + c) / 3f - centro) < 0f) { Vector3 t = b; b = c; c = t; }
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
        }

        /// <summary>Prisma de 'lados' caras entre a y b, con sección elíptica (rx en X, rz en Z) y afinado.</summary>
        public void Segmento(Vector3 a, Vector3 b, float rxA, float rzA, float rxB, float rzB, int lados)
        {
            Vector3 d = (b - a).normalized;
            Vector3 refX = Mathf.Abs(Vector3.Dot(d, Vector3.right)) > 0.9f ? Vector3.forward : Vector3.right;
            Vector3 u = (refX - d * Vector3.Dot(refX, d)).normalized;
            Vector3 w = Vector3.Cross(d, u);
            Vector3 centro = (a + b) * 0.5f;

            var anilloA = new Vector3[lados];
            var anilloB = new Vector3[lados];
            for (int i = 0; i < lados; i++)
            {
                float ang = i * Mathf.PI * 2f / lados;
                float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                anilloA[i] = a + u * (cs * rxA) + w * (sn * rzA);
                anilloB[i] = b + u * (cs * rxB) + w * (sn * rzB);
            }
            for (int i = 0; i < lados; i++)
            {
                int j = (i + 1) % lados;
                Tri(anilloA[i], anilloA[j], anilloB[j], centro);
                Tri(anilloA[i], anilloB[j], anilloB[i], centro);
            }
            for (int i = 1; i < lados - 1; i++)
            {
                Tri(anilloA[0], anilloA[i], anilloA[i + 1], centro);
                Tri(anilloB[0], anilloB[i], anilloB[i + 1], centro);
            }
        }

        /// <summary>Esfera de baja resolución (8 × 4 = 48 triángulos).</summary>
        public void Esfera(Vector3 centro, float r, int segmentos, int anillos)
        {
            Vector3 Punto(int anillo, int seg)
            {
                float lat = Mathf.PI * anillo / anillos;          // 0 = arriba
                float lon = Mathf.PI * 2f * seg / segmentos;
                return centro + new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon)) * r;
            }
            for (int a = 0; a < anillos; a++)
            {
                for (int s = 0; s < segmentos; s++)
                {
                    Vector3 p00 = Punto(a, s), p01 = Punto(a, s + 1), p10 = Punto(a + 1, s), p11 = Punto(a + 1, s + 1);
                    if (a == 0) Tri(p00, p10, p11, centro);
                    else if (a == anillos - 1) Tri(p00, p01, p10, centro);
                    else { Tri(p00, p01, p11, centro); Tri(p00, p11, p10, centro); }
                }
            }
        }

        public void Caja(Vector3 centro, Vector3 tam)
        {
            Vector3 h = tam * 0.5f;
            Vector3 V(float x, float y, float z) => centro + new Vector3(x * h.x, y * h.y, z * h.z);
            Vector3[] p = { V(-1, -1, -1), V(1, -1, -1), V(1, 1, -1), V(-1, 1, -1), V(-1, -1, 1), V(1, -1, 1), V(1, 1, 1), V(-1, 1, 1) };
            int[,] caras = { { 0, 1, 2, 3 }, { 5, 4, 7, 6 }, { 4, 0, 3, 7 }, { 1, 5, 6, 2 }, { 3, 2, 6, 7 }, { 4, 5, 1, 0 } };
            for (int i = 0; i < 6; i++)
            {
                Tri(p[caras[i, 0]], p[caras[i, 1]], p[caras[i, 2]], centro);
                Tri(p[caras[i, 0]], p[caras[i, 2]], p[caras[i, 3]], centro);
            }
        }

        public Mesh CrearMalla()
        {
            var m = new Mesh();
            m.SetVertices(vertices);
            m.SetTriangles(indices, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    // =============================================================================================
    // Assets
    // =============================================================================================

    private static Mesh GuardarMalla(string nombre, Mesh nueva)
    {
        string ruta = $"{RutaMallas}/{nombre}.asset";
        Mesh existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (existente == null)
        {
            AssetDatabase.CreateAsset(nueva, ruta);
            return nueva;
        }
        // Reutiliza el asset (mismo GUID) para no romper las referencias de los prefabs.
        existente.Clear();
        existente.SetVertices(nueva.vertices);
        existente.SetTriangles(nueva.triangles, 0);
        existente.SetNormals(nueva.normals);
        existente.RecalculateBounds();
        existente.name = nombre;
        EditorUtility.SetDirty(existente);
        Object.DestroyImmediate(nueva);
        return existente;
    }

    private static GameObject GuardarPrefab(string nombre, Mesh malla, Material material)
    {
        var go = new GameObject(nombre);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{RutaPrefabs}/{nombre}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static Material ObtenerMaterial(string nombre, Color color)
    {
        string ruta = $"{RutaMateriales}/{nombre}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetColor("_Color", color);
        m.SetFloat("_Smoothness", 0.15f);
        m.SetFloat("_ReceiveShadows", 0f);
        m.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int i = ruta.LastIndexOf('/');
        string padre = ruta.Substring(0, i);
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, ruta.Substring(i + 1));
    }
}
