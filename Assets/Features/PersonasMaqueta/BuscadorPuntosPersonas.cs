// GRUPO 1 – Integrante 2: Puntos válidos sobre los pisos
// ------------------------------------------------------------------------------------------------
// CONTRATO: no cambiar el nombre ni los parámetros de Buscar() sin avisar al coordinador.
//
// Se hace en dos fases para poder regenerar sin volver a lanzar rayos:
//   1. BuscarCandidatos(): rejilla de rayos hacia abajo → TODOS los puntos válidos.
//      Solo funciona con el modelo a escala 1:1 y con colliders (es decir, en OnModeloListo).
//   2. Elegir(): mezcla con la semilla, reparte entre pisos, aplica densidad y separación.
//      No usa física: sirve también para regenerar (tecla P) en Modo Maqueta.
// Buscar() = las dos fases seguidas.
//
// Un punto es válido si:
//   - el impacto es parte del edificio (hijo del contenedor) y no un mueble del Grupo 2
//     (ObjetosAgregados); así también se descarta el suelo de seguridad invisible del visor,
//   - la superficie es casi horizontal (normal.y > 0.7),
//   - está a menos de 0.3 m de alguna losa (NivelesEdificio[i].y − 0.12): descarta techos y escaleras,
//     O es la superficie más baja de su columna y está a menos de 1 m de la base del modelo
//     (planta baja real, por si el visor tomó un escalón o un mueble como nivel),
//   - cabe una persona (cápsula libre de colliders).
// La densidad se calcula con el área de piso (aunque esté ocupada por muebles o pegada a muros),
// no solo con el área libre.
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class BuscadorPuntosPersonas
{
    // Valores ajustables (los usa todo el módulo).
    /// <summary>Separación de la rejilla en metros (se agranda sola en edificios muy grandes).</summary>
    public static float PasoRejilla = 1.5f;
    /// <summary>Máximo de rayos por búsqueda.</summary>
    public static int MaximoRayos = 2500;
    /// <summary>Metros cuadrados de piso válido por persona.</summary>
    public static float AreaPorPersona = 15f;
    /// <summary>Distancia mínima entre dos personas (m).</summary>
    public static float SeparacionMinima = 1.2f;
    /// <summary>Tolerancia vertical respecto a la losa (m).</summary>
    public static float ToleranciaLosa = 0.3f;
    /// <summary>Altura máxima sobre la base del modelo para aceptar la superficie más baja como planta baja (m).</summary>
    public static float AlturaMaximaPlantaBaja = 1.0f;

    /// <summary>NivelesEdificio guarda cada piso ~0.12 m por encima de la losa.</summary>
    private const float AlturaNivelSobreLosa = 0.12f;
    private const float RadioCapsula = 0.35f;
    // La cápsula empieza 5 cm por encima del piso para no tocar la propia losa.
    private const float AlturaCentroInferior = RadioCapsula + 0.05f;
    private const float AlturaCentroSuperior = 1.55f;
    private const string NombreObjetosAgregados = "ObjetosAgregados";

    private static readonly RaycastHit[] bufferRayos = new RaycastHit[64];
    private static readonly Collider[] bufferCapsula = new Collider[16];

    // =============================================================================================
    // API
    // =============================================================================================

    /// <summary>Contrato original: usa el contenedor del visor.</summary>
    public static List<PuntoPersona> Buscar(Bounds limites, IReadOnlyList<Vector3> niveles, int maximo, int semilla)
    {
        VisorArquitecturaManager visor = VisorArquitecturaManager.Instancia;
        return Buscar(limites, niveles, maximo, semilla, visor != null ? visor.ContenedorModelo : null);
    }

    /// <summary>Igual que Buscar(), pero con el contenedor explícito (útil en pruebas).</summary>
    public static List<PuntoPersona> Buscar(Bounds limites, IReadOnlyList<Vector3> niveles, int maximo, int semilla, Transform contenedor)
    {
        List<PuntoPersona> candidatos = BuscarCandidatos(limites, niveles, contenedor, out _, out float areaPiso);
        return Elegir(candidatos, areaPiso, maximo, semilla);
    }

    /// <summary>
    /// Fase 1: todos los puntos válidos (coordenadas de mundo). 'paso' es el lado de la celda de la
    /// rejilla usada; 'areaPiso' son los m² de piso encontrados (libres u ocupados), para la densidad.
    /// </summary>
    public static List<PuntoPersona> BuscarCandidatos(Bounds limites, IReadOnlyList<Vector3> niveles, Transform contenedor, out float paso, out float areaPiso)
    {
        int celdasPiso = 0;
        Stopwatch reloj = Stopwatch.StartNew();
        var candidatos = new List<PuntoPersona>();

        paso = Mathf.Max(0.25f, PasoRejilla);
        float area = limites.size.x * limites.size.z;
        if (area / (paso * paso) > MaximoRayos) paso = Mathf.Sqrt(area / MaximoRayos);
        int nx = Mathf.Max(1, Mathf.CeilToInt(limites.size.x / paso));
        int nz = Mathf.Max(1, Mathf.CeilToInt(limites.size.z / paso));

        Transform objetosAgregados = contenedor != null ? contenedor.Find(NombreObjetosAgregados) : null;
        bool hayNiveles = niveles != null && niveles.Count > 0;
        float yOrigen = limites.max.y + 1f;
        float yMaxPlantaBaja = limites.min.y + AlturaMaximaPlantaBaja;
        float distancia = limites.size.y + 2f;

        Physics.SyncTransforms();

        for (int ix = 0; ix < nx; ix++)
        {
            for (int iz = 0; iz < nz; iz++)
            {
                Vector3 origen = new Vector3(limites.min.x + (ix + 0.5f) * paso, yOrigen, limites.min.z + (iz + 0.5f) * paso);
                int n = LanzarRayoSucesivo(origen, distancia);
                if (n == 0) continue;
                OrdenarPorAltura(bufferRayos, n); // de abajo hacia arriba: orden determinista

                bool esLaMasBaja = true;
                for (int k = 0; k < n; k++)
                {
                    RaycastHit hit = bufferRayos[k];
                    if (hit.normal.y <= 0.7f) continue;
                    if (!EsDelEdificio(hit.collider.transform, contenedor, objetosAgregados)) continue;
                    bool plantaBajaReal = esLaMasBaja && hit.point.y <= yMaxPlantaBaja;
                    esLaMasBaja = false;

                    int piso;
                    if (hayNiveles)
                    {
                        piso = PisoCercano(hit.point.y, niveles);
                        if (piso < 0 && plantaBajaReal) piso = 0;
                        if (piso < 0) continue;
                    }
                    else
                    {
                        // Sin niveles: solo la superficie válida más baja, y solo si está cerca de la base
                        // (un alero en voladizo también es "la más baja" de su columna).
                        if (!plantaBajaReal) break;
                        piso = 0;
                    }

                    celdasPiso++;
                    if (!HayEspacioLibre(hit.point)) { if (!hayNiveles) break; continue; }

                    candidatos.Add(new PuntoPersona { posicion = hit.point, piso = piso });
                    if (!hayNiveles) break;
                }
            }
        }

        areaPiso = celdasPiso * paso * paso;
        reloj.Stop();
        Debug.Log($"[G1 Personas] Búsqueda: {nx * nz} rayos (paso {paso:0.00} m), {areaPiso:0} m² de piso, {candidatos.Count} puntos válidos, {reloj.Elapsed.TotalMilliseconds:0.0} ms.");
        return candidatos;
    }

    /// <summary>
    /// Fase 2: elige hasta 'maximo' puntos (y 1 cada AreaPorPersona m² de 'areaPiso'), repartidos por
    /// turnos entre pisos y separados al menos SeparacionMinima. Determinista para la misma semilla.
    /// Los puntos deben estar a escala 1:1 (mundo al cargar, o locales del contenedor).
    /// </summary>
    public static List<PuntoPersona> Elegir(List<PuntoPersona> candidatos, float areaPiso, int maximo, int semilla)
    {
        var elegidos = new List<PuntoPersona>();
        if (candidatos == null || candidatos.Count == 0 || maximo <= 0) return elegidos;

        int cupo = Mathf.Min(maximo, Mathf.Max(1, Mathf.FloorToInt(areaPiso / AreaPorPersona)));

        // Mezcla de Fisher-Yates con System.Random (no depende del estado de UnityEngine.Random).
        var mezcla = new List<PuntoPersona>(candidatos);
        var azar = new System.Random(semilla);
        for (int i = mezcla.Count - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            PuntoPersona t = mezcla[i]; mezcla[i] = mezcla[j]; mezcla[j] = t;
        }

        // Colas por piso (en el orden mezclado).
        int pisos = 0;
        foreach (PuntoPersona p in mezcla) pisos = Mathf.Max(pisos, p.piso + 1);
        var colas = new List<PuntoPersona>[pisos];
        for (int i = 0; i < pisos; i++) colas[i] = new List<PuntoPersona>();
        foreach (PuntoPersona p in mezcla) colas[p.piso].Add(p);
        var indices = new int[pisos];
        var porPiso = new int[pisos];

        float sep2 = SeparacionMinima * SeparacionMinima;
        bool avanzo = true;
        while (elegidos.Count < cupo && avanzo)
        {
            avanzo = false;
            for (int piso = 0; piso < pisos && elegidos.Count < cupo; piso++)
            {
                List<PuntoPersona> cola = colas[piso];
                while (indices[piso] < cola.Count)
                {
                    PuntoPersona p = cola[indices[piso]++];
                    if (!LejosDeTodos(p.posicion, elegidos, sep2)) continue;
                    elegidos.Add(p);
                    porPiso[piso]++;
                    avanzo = true;
                    break;
                }
            }
        }

        Debug.Log($"[G1 Personas] Elegidas {elegidos.Count} de {candidatos.Count} (cupo {cupo}, semilla {semilla}). Por piso: {string.Join(", ", porPiso)}.");
        return elegidos;
    }

    // =============================================================================================
    // Auxiliares
    // =============================================================================================

    /// <summary>
    /// Todas las superficies bajo 'origen', aunque varias sean del MISMO collider. RaycastAll devuelve
    /// un solo impacto por collider: con un .glb unido en una sola malla solo vería el techo. Aquí se
    /// relanza el rayo 1 cm por debajo de cada impacto (las caras inferiores no cuentan: son caras traseras).
    /// </summary>
    private static int LanzarRayoSucesivo(Vector3 origen, float distancia)
    {
        int n = 0;
        while (n < bufferRayos.Length && distancia > 0f &&
               Physics.Raycast(origen, Vector3.down, out RaycastHit hit, distancia, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            bufferRayos[n++] = hit;
            float avance = hit.distance + 0.01f;
            origen += Vector3.down * avance;
            distancia -= avance;
        }
        return n;
    }

    private static bool EsDelEdificio(Transform t, Transform contenedor, Transform objetosAgregados)
    {
        if (contenedor == null) return true;
        if (!t.IsChildOf(contenedor)) return false;
        return objetosAgregados == null || !t.IsChildOf(objetosAgregados);
    }

    /// <summary>Índice del piso cuya losa está a menos de ToleranciaLosa del punto, o -1.</summary>
    private static int PisoCercano(float y, IReadOnlyList<Vector3> niveles)
    {
        int mejor = -1;
        float mejorDist = ToleranciaLosa;
        for (int i = 0; i < niveles.Count; i++)
        {
            float d = Mathf.Abs(y - (niveles[i].y - AlturaNivelSobreLosa));
            if (d < mejorDist) { mejorDist = d; mejor = i; }
        }
        return mejor;
    }

    /// <summary>
    /// ¿Cabe una persona? Cualquier collider (sin triggers) dentro de la cápsula lo impide,
    /// salvo el CharacterController del jugador, que no es parte del edificio.
    /// </summary>
    private static bool HayEspacioLibre(Vector3 punto)
    {
        int n = Physics.OverlapCapsuleNonAlloc(
            punto + Vector3.up * AlturaCentroInferior,
            punto + Vector3.up * AlturaCentroSuperior,
            RadioCapsula, bufferCapsula, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < n; i++)
        {
            if (!(bufferCapsula[i] is CharacterController)) return false;
        }
        return true;
    }

    private static bool LejosDeTodos(Vector3 p, List<PuntoPersona> elegidos, float sep2)
    {
        for (int i = 0; i < elegidos.Count; i++)
        {
            if ((elegidos[i].posicion - p).sqrMagnitude < sep2) return false;
        }
        return true;
    }

    /// <summary>Inserción (n pequeño) por altura ascendente, sin asignar memoria.</summary>
    private static void OrdenarPorAltura(RaycastHit[] hits, int n)
    {
        for (int i = 1; i < n; i++)
        {
            RaycastHit actual = hits[i];
            int j = i - 1;
            while (j >= 0 && hits[j].point.y > actual.point.y) { hits[j + 1] = hits[j]; j--; }
            hits[j + 1] = actual;
        }
    }
}
