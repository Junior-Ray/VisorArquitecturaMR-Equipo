// GRUPO 2 – Catálogo híbrido: escritor .glb mínimo (solo Editor)
// ------------------------------------------------------------------------------------------------
// Convierte un objeto armado con mallas (por ejemplo, primitivas) en un .glb listo para el catálogo
// remoto, sin depender del módulo de exportación de glTFast (que no es visible desde Assembly-CSharp).
//   - Une todas las piezas en UNA malla con una sub-malla por material (menos draw calls en Quest).
//   - Coordenadas: Unity (mano izquierda) → glTF (mano derecha): se invierte X y el orden de los
//     triángulos, que es justo lo que deshace glTFast al importar. El frente +Z se conserva.
//   - Material: color base, metálico, rugosidad (1 - suavidad) y emisión. Sin texturas.
// El objeto debe estar normalizado: metros, pivote en la base, frente hacia +Z.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public static class EscritorGLB
{
    private class Grupo
    {
        public Material material;
        public readonly List<Vector3> posiciones = new List<Vector3>();
        public readonly List<Vector3> normales = new List<Vector3>();
        public readonly List<int> indices = new List<int>();
    }

    /// <summary>Devuelve los bytes del .glb de 'raiz' (en su espacio local) y cuenta sus triángulos.</summary>
    public static byte[] Generar(GameObject raiz, out int triangulos)
    {
        List<Grupo> grupos = new List<Grupo>();
        Matrix4x4 aLocal = raiz.transform.worldToLocalMatrix;
        triangulos = 0;

        foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>())
        {
            Mesh malla = mf.sharedMesh;
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (malla == null || mr == null) continue;

            Matrix4x4 m = aLocal * mf.transform.localToWorldMatrix;
            Matrix4x4 mn = m.inverse.transpose;
            Vector3[] v = malla.vertices;
            Vector3[] n = malla.normals;

            for (int s = 0; s < malla.subMeshCount; s++)
            {
                Material mat = mr.sharedMaterials.Length > s ? mr.sharedMaterials[s] : mr.sharedMaterial;
                Grupo g = grupos.Find(x => x.material == mat);
                if (g == null) { g = new Grupo { material = mat }; grupos.Add(g); }

                int baseIndice = g.posiciones.Count;
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(v[i]);
                    Vector3 q = n.Length == v.Length ? mn.MultiplyVector(n[i]).normalized : Vector3.up;
                    g.posiciones.Add(new Vector3(-p.x, p.y, p.z));
                    g.normales.Add(new Vector3(-q.x, q.y, q.z));
                }
                int[] tri = malla.GetTriangles(s);
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    // Al invertir X se invierte el sentido: (a, b, c) → (a, c, b).
                    g.indices.Add(baseIndice + tri[i]);
                    g.indices.Add(baseIndice + tri[i + 2]);
                    g.indices.Add(baseIndice + tri[i + 1]);
                }
                triangulos += tri.Length / 3;
            }
        }

        return Empaquetar(raiz.name, grupos);
    }

    private static byte[] Empaquetar(string nombre, List<Grupo> grupos)
    {
        MemoryStream bin = new MemoryStream();
        BinaryWriter w = new BinaryWriter(bin);
        StringBuilder accesores = new StringBuilder();
        StringBuilder vistas = new StringBuilder();
        StringBuilder primitivas = new StringBuilder();
        StringBuilder materiales = new StringBuilder();
        int nAcc = 0;
        int nVistas = 0;

        for (int gi = 0; gi < grupos.Count; gi++)
        {
            Grupo g = grupos[gi];
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (Vector3 p in g.posiciones) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }

            int vPos = Vista(vistas, ref nVistas, bin, 34962, () => { foreach (Vector3 p in g.posiciones) EscribirV3(w, p); });
            int vNor = Vista(vistas, ref nVistas, bin, 34962, () => { foreach (Vector3 p in g.normales) EscribirV3(w, p); });
            int vInd = Vista(vistas, ref nVistas, bin, 34963, () => { foreach (int i in g.indices) w.Write((uint)i); });

            Separar(accesores);
            accesores.Append("{\"bufferView\":").Append(vPos).Append(",\"componentType\":5126,\"count\":").Append(g.posiciones.Count)
                     .Append(",\"type\":\"VEC3\",\"min\":").Append(V3(min)).Append(",\"max\":").Append(V3(max)).Append('}');
            Separar(accesores);
            accesores.Append("{\"bufferView\":").Append(vNor).Append(",\"componentType\":5126,\"count\":").Append(g.normales.Count)
                     .Append(",\"type\":\"VEC3\"}");
            Separar(accesores);
            accesores.Append("{\"bufferView\":").Append(vInd).Append(",\"componentType\":5125,\"count\":").Append(g.indices.Count)
                     .Append(",\"type\":\"SCALAR\"}");

            Separar(primitivas);
            primitivas.Append("{\"attributes\":{\"POSITION\":").Append(nAcc).Append(",\"NORMAL\":").Append(nAcc + 1)
                      .Append("},\"indices\":").Append(nAcc + 2).Append(",\"material\":").Append(gi).Append('}');
            nAcc += 3;

            Separar(materiales);
            materiales.Append(MaterialJson(g.material));
        }

        StringBuilder json = new StringBuilder();
        json.Append("{\"asset\":{\"version\":\"2.0\",\"generator\":\"VisorArquitecturaMR Grupo 2\"},")
            .Append("\"scene\":0,\"scenes\":[{\"nodes\":[0]}],")
            .Append("\"nodes\":[{\"name\":\"").Append(Escapar(nombre)).Append("\",\"mesh\":0}],")
            .Append("\"meshes\":[{\"name\":\"").Append(Escapar(nombre)).Append("\",\"primitives\":[").Append(primitivas).Append("]}],")
            .Append("\"materials\":[").Append(materiales).Append("],")
            .Append("\"accessors\":[").Append(accesores).Append("],")
            .Append("\"bufferViews\":[").Append(vistas).Append("],")
            .Append("\"buffers\":[{\"byteLength\":").Append(bin.Length).Append("}]}");

        byte[] jsonBytes = Encoding.UTF8.GetBytes(json.ToString());
        int jsonRelleno = (4 - jsonBytes.Length % 4) % 4;
        int binRelleno = (int)((4 - bin.Length % 4) % 4);
        int total = 12 + 8 + jsonBytes.Length + jsonRelleno + 8 + (int)bin.Length + binRelleno;

        MemoryStream salida = new MemoryStream(total);
        BinaryWriter o = new BinaryWriter(salida);
        o.Write(0x46546C67u); // "glTF"
        o.Write(2u);
        o.Write((uint)total);
        o.Write((uint)(jsonBytes.Length + jsonRelleno));
        o.Write(0x4E4F534Au); // "JSON"
        o.Write(jsonBytes);
        for (int i = 0; i < jsonRelleno; i++) o.Write((byte)0x20);
        o.Write((uint)(bin.Length + binRelleno));
        o.Write(0x004E4942u); // "BIN"
        o.Write(bin.ToArray());
        for (int i = 0; i < binRelleno; i++) o.Write((byte)0);
        return salida.ToArray();
    }

    /// <summary>Escribe un bloque en el buffer binario y agrega su bufferView. Devuelve el índice de la vista.</summary>
    private static int Vista(StringBuilder vistas, ref int contador, MemoryStream bin, int destino, System.Action escribir)
    {
        long inicio = bin.Length;
        escribir();
        long largo = bin.Length - inicio;
        int indice = contador++;
        Separar(vistas);
        vistas.Append("{\"buffer\":0,\"byteOffset\":").Append(inicio).Append(",\"byteLength\":").Append(largo)
              .Append(",\"target\":").Append(destino).Append('}');
        return indice;
    }

    private static string MaterialJson(Material m)
    {
        Color c = Color.white;
        float metal = 0f, suavidad = 0.5f;
        Color emision = Color.black;
        string nombre = m != null ? m.name : "Material";
        if (m != null)
        {
            if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
            else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
            if (m.HasProperty("_Metallic")) metal = m.GetFloat("_Metallic");
            if (m.HasProperty("_Smoothness")) suavidad = m.GetFloat("_Smoothness");
            if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor")) emision = m.GetColor("_EmissionColor");
        }
        // glTF guarda colores en espacio lineal.
        Color cl = c.linear, el = emision.linear;
        StringBuilder sb = new StringBuilder();
        sb.Append("{\"name\":\"").Append(Escapar(nombre)).Append("\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[")
          .Append(F(cl.r)).Append(',').Append(F(cl.g)).Append(',').Append(F(cl.b)).Append(',').Append(F(c.a))
          .Append("],\"metallicFactor\":").Append(F(metal)).Append(",\"roughnessFactor\":").Append(F(1f - suavidad)).Append('}');
        if (el.maxColorComponent > 0f)
            sb.Append(",\"emissiveFactor\":[").Append(F(Mathf.Clamp01(el.r))).Append(',').Append(F(Mathf.Clamp01(el.g)))
              .Append(',').Append(F(Mathf.Clamp01(el.b))).Append(']');
        sb.Append('}');
        return sb.ToString();
    }

    private static void EscribirV3(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    // min/max deben coincidir EXACTAMENTE con los float del buffer: formato de ida y vuelta.
    private static string V3(Vector3 v) => "[" + R(v.x) + "," + R(v.y) + "," + R(v.z) + "]";
    private static string R(float x) => x.ToString("R", CultureInfo.InvariantCulture);
    private static string F(float x) => x.ToString("0.######", CultureInfo.InvariantCulture);
    private static void Separar(StringBuilder sb) { if (sb.Length > 0) sb.Append(','); }
    private static string Escapar(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
}
