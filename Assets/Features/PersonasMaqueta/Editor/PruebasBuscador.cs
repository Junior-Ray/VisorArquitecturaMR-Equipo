// GRUPO 1 – Integrante 2: Pruebas del buscador de puntos
// ------------------------------------------------------------------------------------------------
// Menú: Visor → Grupo 1 → Probar buscador
// Modo batch: -executeMethod PruebasBuscador.Ejecutar
//
// Arma con primitivas, en una escena temporal, un edificio de prueba de 2 pisos:
//   losas con la cara superior en 0 m y 3 m, cubierta en 6 m, un muro interior en cada piso,
//   un mueble del Grupo 2 (bajo ObjetosAgregados) y un "suelo de seguridad" fuera del contenedor.
// Llama a Buscar() y escribe PASA / FALLA por cada chequeo. Al final borra todo lo que creó.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PruebasBuscador
{
    // Lejos del origen para no chocar con nada de la escena abierta (si se usa desde el menú).
    private static readonly Vector3 Origen = new Vector3(5000f, 0f, 5000f);
    private const float AnchoX = 12f, FondoZ = 10f;
    private const float MuroGrosor = 0.2f;
    // El muro coincide con una columna de la rejilla (x = 0.75 con paso 1.5) para que la prueba exija descartar puntos.
    private const float MuroX = 0.75f;

    private static int pasan, fallan;

    [MenuItem("Visor/Grupo 1/Probar buscador")]
    private static void EjecutarDesdeMenu() { Ejecutar(); }

    public static void Ejecutar()
    {
        pasan = 0; fallan = 0;
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[G1 Pruebas] Detén el modo Play antes de probar el buscador.");
            return;
        }

        // Con una escena guardada abierta (uso desde el menú) se trabaja en una escena aditiva temporal.
        // En modo batch la escena activa es "Untitled": ahí se usa una escena vacía normal.
        Scene anterior = SceneManager.GetActiveScene();
        bool aditiva = anterior.IsValid() && !string.IsNullOrEmpty(anterior.path);
        if (!aditiva && anterior.isDirty && !Application.isBatchMode)
        {
            Debug.LogError("[G1 Pruebas] Guarda o cierra la escena sin título antes de probar el buscador.");
            return;
        }
        Scene temporal = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, aditiva ? NewSceneMode.Additive : NewSceneMode.Single);
        SceneManager.SetActiveScene(temporal);

        try
        {
            ProbarEdificio();
        }
        finally
        {
            if (aditiva)
            {
                SceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(temporal, true);
            }
        }

        Debug.Log($"[G1 Pruebas] RESULTADO: {pasan} PASA, {fallan} FALLA");
    }

    private static void ProbarEdificio()
    {
        // ---- Edificio de prueba ----
        Transform contenedor = new GameObject("Contenedor_Prueba").transform;
        contenedor.position = Origen;

        Caja(contenedor, "Losa_PB", new Vector3(0f, -0.1f, 0f), new Vector3(AnchoX, 0.2f, FondoZ));
        Caja(contenedor, "Losa_P1", new Vector3(0f, 2.9f, 0f), new Vector3(AnchoX, 0.2f, FondoZ));
        Caja(contenedor, "Cubierta", new Vector3(0f, 5.9f, 0f), new Vector3(AnchoX, 0.2f, FondoZ));
        // Muro interior (en ambos pisos, de losa a losa).
        Caja(contenedor, "Muro_PB", new Vector3(MuroX, 1.4f, 0f), new Vector3(MuroGrosor, 2.8f, FondoZ));
        Caja(contenedor, "Muro_P1", new Vector3(MuroX, 4.4f, 0f), new Vector3(MuroGrosor, 2.8f, FondoZ));
        // Mueble del Grupo 2 en planta baja (su tapa en y = 0.8 no debe contar como piso y debe bloquear).
        Transform agregados = new GameObject("ObjetosAgregados").transform;
        agregados.SetParent(contenedor, false);
        Caja(agregados, "Mueble", new Vector3(3f, 0.4f, 2f), new Vector3(1.6f, 0.8f, 1.6f));
        // Suelo de seguridad del visor: fuera del contenedor, justo debajo de la planta baja.
        GameObject suelo = new GameObject("Suelo_Seguridad_Prueba");
        suelo.transform.position = Origen + new Vector3(0f, -0.25f, 0f);
        suelo.AddComponent<BoxCollider>().size = new Vector3(400f, 0.1f, 400f);

        Physics.SyncTransforms();

        Bounds limites = new Bounds(Origen + new Vector3(0f, 2.9f, 0f), new Vector3(AnchoX, 6.2f, FondoZ));
        var niveles = new List<Vector3> { Origen + new Vector3(0f, 0.12f, 0f), Origen + new Vector3(0f, 3.12f, 0f) };

        // ---- Búsqueda ----
        List<PuntoPersona> puntos = BuscadorPuntosPersonas.Buscar(limites, niveles, 30, 12345, contenedor);
        int en0 = 0, en1 = 0, sobreCubierta = 0, enMuro = 0, enMueble = 0, fueraDeLosa = 0, pisoMal = 0;
        foreach (PuntoPersona p in puntos)
        {
            Vector3 l = p.posicion - Origen;
            if (p.piso == 0) en0++; else if (p.piso == 1) en1++;
            if (l.y > 4f) sobreCubierta++;
            if (Mathf.Abs(l.x - MuroX) < MuroGrosor * 0.5f + 0.35f - 0.001f) enMuro++;
            // Distancia en planta desde el punto hasta la huella del mueble (1.6 × 1.6 m centrado en 3, 2).
            float dx = Mathf.Max(Mathf.Abs(l.x - 3f) - 0.8f, 0f), dz = Mathf.Max(Mathf.Abs(l.z - 2f) - 0.8f, 0f);
            if (l.y < 1f && Mathf.Sqrt(dx * dx + dz * dz) < 0.35f - 0.001f) enMueble++;
            if (Mathf.Abs(l.y) > 0.01f && Mathf.Abs(l.y - 3f) > 0.01f) fueraDeLosa++;
            if ((p.piso == 0 && l.y > 1f) || (p.piso == 1 && l.y < 2f)) pisoMal++;
        }
        Debug.Log($"[G1 Pruebas] Puntos: {puntos.Count} (piso 0: {en0}, piso 1: {en1})");

        Chequear("Hay puntos en ambos pisos", en0 > 0 && en1 > 0, $"piso 0: {en0}, piso 1: {en1}");
        Chequear("Ninguno sobre la cubierta", sobreCubierta == 0, $"{sobreCubierta} sobre la cubierta");
        Chequear("Ninguno dentro ni pegado al muro", enMuro == 0, $"{enMuro} a menos de 0.45 m del eje del muro");
        Chequear("Ninguno sobre ni dentro del mueble del Grupo 2", enMueble == 0, $"{enMueble} en el mueble");
        Chequear("Todos apoyados en una losa (ni el suelo de seguridad ni flotando)", fueraDeLosa == 0, $"{fueraDeLosa} fuera de las losas");
        Chequear("El índice de piso corresponde a la altura", pisoMal == 0, $"{pisoMal} con piso equivocado");
        Chequear("Separación mínima de 1.2 m", SeparacionMinima(puntos) >= BuscadorPuntosPersonas.SeparacionMinima - 0.001f,
            $"mínima {SeparacionMinima(puntos):0.00} m");

        // Densidad: 2 pisos de ~120 m² → como mucho 1 cada 15 m².
        float areaTotal = 2f * AnchoX * FondoZ;
        Chequear("Densidad de 1 persona cada ~15 m² o menos", puntos.Count <= Mathf.CeilToInt(areaTotal / BuscadorPuntosPersonas.AreaPorPersona),
            $"{puntos.Count} personas en {areaTotal} m²");

        // ---- Máximo y determinismo ----
        List<PuntoPersona> tres = BuscadorPuntosPersonas.Buscar(limites, niveles, 3, 12345, contenedor);
        Chequear("Respeta el máximo", tres.Count == 3, $"pedidas 3, devueltas {tres.Count}");

        List<PuntoPersona> repetidos = BuscadorPuntosPersonas.Buscar(limites, niveles, 30, 12345, contenedor);
        Chequear("Misma semilla = mismo resultado", Iguales(puntos, repetidos), "las listas difieren");

        List<PuntoPersona> otraSemilla = BuscadorPuntosPersonas.Buscar(limites, niveles, 30, 999, contenedor);
        Chequear("Otra semilla = otra distribución", !Iguales(puntos, otraSemilla), "las listas son iguales");

        // ---- Sin niveles: solo la superficie más baja ----
        List<PuntoPersona> sinNiveles = BuscadorPuntosPersonas.Buscar(limites, new List<Vector3>(), 30, 12345, contenedor);
        bool soloPB = sinNiveles.Count > 0;
        foreach (PuntoPersona p in sinNiveles) if (Mathf.Abs(p.posicion.y - Origen.y) > 0.01f) soloPB = false;
        Chequear("Sin niveles: solo la superficie más baja", soloPB, $"{sinNiveles.Count} puntos, alguno fuera de planta baja");

        Object.DestroyImmediate(contenedor.gameObject);
        Object.DestroyImmediate(suelo);
    }

    // =============================================================================================

    private static void Caja(Transform padre, string nombre, Vector3 posLocal, Vector3 tam)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        go.transform.localScale = tam;
    }

    private static void Chequear(string nombre, bool ok, string detalle)
    {
        if (ok) { pasan++; Debug.Log($"[G1 Pruebas] PASA  {nombre}"); }
        else { fallan++; Debug.LogError($"[G1 Pruebas] FALLA {nombre}: {detalle}"); }
    }

    private static float SeparacionMinima(List<PuntoPersona> puntos)
    {
        float min = float.MaxValue;
        for (int i = 0; i < puntos.Count; i++)
            for (int j = i + 1; j < puntos.Count; j++)
                min = Mathf.Min(min, Vector3.Distance(puntos[i].posicion, puntos[j].posicion));
        return min;
    }

    private static bool Iguales(List<PuntoPersona> a, List<PuntoPersona> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].piso != b[i].piso || (a[i].posicion - b[i].posicion).sqrMagnitude > 1e-8f) return false;
        return true;
    }
}
