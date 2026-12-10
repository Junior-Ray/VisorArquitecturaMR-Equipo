// GRUPO 2 – Integrante 2: Intérprete de comandos
// ------------------------------------------------------------------------------------------------
// CONTRATO: Interpretar(texto, catalogo) → Comando. La UI y la voz terminan aquí.
//
// Funcionamiento:
//   1. Minúsculas, sin tildes, sin signos de puntuación, espacios simples.
//   2. Se separan las palabras y se quita el relleno (un, una, el, la, por favor, eh, oye...).
//   3. La primera palabra que sea verbo decide la acción (tablas de verbos de abajo). También se
//      reconocen con pronombres pegados: "colócame", "ponme", "quítalo", "gíralo", "dale".
//      Borrar + "todo/todos/todas" → EliminarTodo; borrar sin más, o "deshacer" → EliminarUltimo.
//      "limpiar/vaciar" → EliminarTodo. "dale la vuelta" → Rotar.
//      Mostrar/ver/abrir + categoría ("muestra cocina") → MostrarCategoria (cambia la pestaña).
//   4. El objeto es lo primero que el catálogo reconoce: antes frases de 3 y 2 palabras
//      ("mesa de centro", "mesa de noche") y luego palabras sueltas (id, etiqueta, sinónimo o plural).
//      Si no hay verbo pero sí objeto ("silla") → Colocar.
// Para ampliar: agregar palabras a las tablas; los objetos y categorías nuevos van en el catálogo.
// Pruebas: menú Visor → Grupo 2 → Probar intérprete (Editor/PruebasInterprete.cs).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Text;

public enum AccionComando { Desconocido, Colocar, EliminarUltimo, EliminarTodo, Rotar, MostrarCategoria }

public struct Comando
{
    public AccionComando accion;
    public string idObjeto;       // vacío si la acción no usa objeto
    public string textoOriginal;
    public string idCategoria;    // MostrarCategoria: id de la categoría ("" = todas)
}

public static class InterpreteComandos
{
    // Acciones intermedias que se resuelven con el resto de la frase.
    private const AccionComando Borrar = (AccionComando)(-1);
    private const AccionComando Mostrar = (AccionComando)(-2);

    // Verbos ya normalizados (sin tildes, ñ → n): infinitivo, imperativo (tú/usted), 1.ª plural y
    // algunas formas habladas ("me pones una silla"). Los pronombres pegados se quitan aparte.
    private static readonly string[] VerbosColocar =
    {
        "colocar", "coloca", "coloque", "coloques", "coloquen", "coloquemos", "colocas",
        "poner", "pon", "ponga", "pongas", "pongan", "pongamos", "pones", "pone",
        "agregar", "agrega", "agregue", "agregues", "agreguen", "agreguemos", "agregas",
        "anadir", "anade", "anada", "anadas", "anadan", "anadamos", "anades",
        "insertar", "inserta", "inserte", "insertes",
        "crear", "crea", "cree", "crees", "creemos",
        "meter", "mete", "meta", "metas",
        "ubicar", "ubica", "ubique", "ubiques",
        "instalar", "instala", "instale",
        "situar", "situa", "situe",
        "traer", "trae", "traiga", "traigas",
        "dar", "da", "de",
        "sumar", "suma", "sume",
    };
    private static readonly string[] VerbosBorrar =
    {
        "eliminar", "elimina", "elimine", "elimines", "eliminemos",
        "borrar", "borra", "borre", "borres", "borremos",
        "quitar", "quita", "quite", "quites", "quitemos",
        "sacar", "saca", "saque", "saques", "saquemos",
        "remover", "remueve", "remueva",
        "retirar", "retira", "retire",
        "descartar", "descarta", "descarte",
        "desaparecer", "desaparece",
    };
    private static readonly string[] VerbosLimpiar =
    {
        "limpiar", "limpia", "limpie", "vaciar", "vacia", "vacie", "reiniciar", "reinicia",
    };
    private static readonly string[] VerbosDeshacer =
    {
        "deshacer", "deshaz", "deshace", "anular", "anula", "anule", "revertir", "revierte",
    };
    private static readonly string[] VerbosGirar =
    {
        "girar", "gira", "gire", "gires", "giremos",
        "rotar", "rota", "rote", "rotes",
        "voltear", "voltea", "voltee",
        "virar", "vira", "orientar", "orienta",
    };
    private static readonly string[] VerbosMostrar =
    {
        "mostrar", "muestra", "muestre", "muestrame", "ver", "ve", "veamos", "abrir", "abre", "abra",
        "cambiar", "cambia", "categoria", "categorias", "seccion", "pestana",
    };

    private static readonly Dictionary<string, AccionComando> Verbos = CrearVerbos();

    private static Dictionary<string, AccionComando> CrearVerbos()
    {
        Dictionary<string, AccionComando> d = new Dictionary<string, AccionComando>();
        void Sumar(string[] lista, AccionComando a) { foreach (string v in lista) if (!d.ContainsKey(v)) d.Add(v, a); }
        Sumar(VerbosColocar, AccionComando.Colocar);
        Sumar(VerbosBorrar, Borrar);
        Sumar(VerbosLimpiar, AccionComando.EliminarTodo);
        Sumar(VerbosDeshacer, AccionComando.EliminarUltimo);
        Sumar(VerbosGirar, AccionComando.Rotar);
        Sumar(VerbosMostrar, Mostrar);
        return d;
    }

    // Pronombres que se pegan al verbo: "colócamela", "ponme", "quítalo", "dale". Del más largo al más corto.
    private static readonly string[] Encliticos =
        { "melos", "melas", "selos", "selas", "melo", "mela", "selo", "sela", "noslo", "nosla",
          "nos", "los", "las", "les", "me", "te", "se", "lo", "la", "le" };

    private static readonly HashSet<string> Relleno = new HashSet<string>
    {
        "un", "una", "unos", "unas", "el", "la", "los", "las", "lo", "le", "me", "te", "se", "nos",
        "por", "favor", "porfa", "porfavor", "plis", "please",
        "quiero", "quisiera", "queria", "necesito", "puedes", "podrias", "podria", "puede", "pueden",
        "deseo", "gustaria", "vamos", "hay", "que", "de", "del", "al", "a", "en", "y", "con", "para",
        "aqui", "ahi", "alli", "aca", "alla", "eh", "em", "mm", "mmm", "este", "esta", "esto", "ese", "esa",
        "oye", "hola", "bueno", "ok", "okay", "ya", "pues", "ahora", "tambien", "mas", "otro", "otra",
        "nuevo", "nueva", "mi", "mis", "tu", "su", "piso", "suelo", "vez", "ir",
        "objeto", "objetos", "cosa", "cosas", "solo", "nomas", "porfis"
    };

    private static readonly HashSet<string> MarcasTodo = new HashSet<string> { "todo", "todos", "todas", "toditos", "todito" };
    private static readonly HashSet<string> MarcasUltimo = new HashSet<string> { "ultimo", "ultima", "anterior" };
    private static readonly HashSet<string> MarcasGiro = new HashSet<string> { "vuelta", "vueltas" };

    public static Comando Interpretar(string texto, CatalogoObjetos catalogo)
    {
        Comando c = new Comando
        {
            accion = AccionComando.Desconocido,
            idObjeto = "",
            textoOriginal = texto,
            idCategoria = ""
        };

        if (string.IsNullOrWhiteSpace(texto)) return c;

        bool hayVerbo = false;
        AccionComando verbo = AccionComando.Desconocido;
        bool todo = false;
        bool giro = false;

        List<string> palabras = Palabras(texto);
        bool[] usada = new bool[palabras.Count];
        BuscarNombresCompuestos(palabras, usada, catalogo, ref c);

        for (int i = 0; i < palabras.Count; i++)
        {
            if (usada[i]) continue;
            string palabra = palabras[i];
            if (!hayVerbo && BuscarVerbo(palabra, out AccionComando v)) { verbo = v; hayVerbo = true; continue; }
            if (Relleno.Contains(palabra)) continue;
            if (MarcasTodo.Contains(palabra)) { todo = true; continue; }
            if (MarcasUltimo.Contains(palabra)) continue;
            if (MarcasGiro.Contains(palabra)) { giro = true; continue; }
            if (catalogo == null) continue;

            if (c.idObjeto.Length == 0)
            {
                EntradaObjeto e = catalogo.Buscar(palabra);
                if (e != null) c.idObjeto = e.id;
            }
            if (c.idCategoria.Length == 0)
            {
                CategoriaObjeto cat = catalogo.BuscarCategoria(palabra);
                if (cat != null) c.idCategoria = cat.id;
            }
        }

        if (giro && (!hayVerbo || verbo == AccionComando.Colocar || verbo == AccionComando.Rotar))
        {
            c.accion = AccionComando.Rotar; // "dale la vuelta", "media vuelta".
        }
        else if (!hayVerbo)
        {
            // "silla" → colocar silla. "ultimo" o "todo" solos no bastan.
            if (c.idObjeto.Length > 0) c.accion = AccionComando.Colocar;
        }
        else if (verbo == Borrar)
        {
            c.accion = todo ? AccionComando.EliminarTodo : AccionComando.EliminarUltimo;
        }
        else if (verbo == Mostrar)
        {
            // "muestra cocina" → pestaña Cocina; "muestra todo" → todas. La categoría gana al objeto
            // ("cocina" es categoría y también sinónimo de la estufa).
            if (c.idCategoria.Length > 0 || todo) c.accion = AccionComando.MostrarCategoria;
            if (todo && c.idCategoria.Length == 0) c.idCategoria = "";
        }
        else if (verbo == AccionComando.Colocar)
        {
            // "pon" sin objeto conocido no se puede ejecutar.
            if (c.idObjeto.Length > 0) c.accion = AccionComando.Colocar;
        }
        else
        {
            c.accion = verbo;
        }

        // Solo Colocar y Rotar llevan objeto; solo MostrarCategoria lleva categoría.
        if (c.accion != AccionComando.Colocar && c.accion != AccionComando.Rotar) c.idObjeto = "";
        if (c.accion != AccionComando.MostrarCategoria) c.idCategoria = "";
        return c;
    }

    /// <summary>
    /// Nombres de 3 y 2 palabras ("mesa de centro", "silla de oficina"): tienen prioridad sobre las
    /// palabras sueltas. Marca como usadas las palabras que forman el nombre.
    /// </summary>
    private static void BuscarNombresCompuestos(List<string> palabras, bool[] usada, CatalogoObjetos catalogo, ref Comando c)
    {
        if (catalogo == null) return;
        for (int n = 3; n >= 2; n--)
        {
            for (int i = 0; i + n <= palabras.Count; i++)
            {
                bool libre = true;
                for (int k = i; k < i + n; k++) libre &= !usada[k];
                if (!libre) continue;

                string frase = string.Join(" ", palabras.GetRange(i, n));
                bool encontrado = false;
                if (c.idObjeto.Length == 0)
                {
                    EntradaObjeto e = catalogo.Buscar(frase);
                    if (e != null) { c.idObjeto = e.id; encontrado = true; }
                }
                if (!encontrado && c.idCategoria.Length == 0)
                {
                    CategoriaObjeto cat = catalogo.BuscarCategoria(frase);
                    if (cat != null) { c.idCategoria = cat.id; encontrado = true; }
                }
                if (encontrado) for (int k = i; k < i + n; k++) usada[k] = true;
            }
        }
    }

    /// <summary>Verbo de la tabla, también con pronombres pegados ("colocame" → "coloca").</summary>
    private static bool BuscarVerbo(string palabra, out AccionComando accion)
    {
        if (Verbos.TryGetValue(palabra, out accion)) return true;
        foreach (string suf in Encliticos)
        {
            if (palabra.Length > suf.Length + 1 && palabra.EndsWith(suf) &&
                Verbos.TryGetValue(palabra.Substring(0, palabra.Length - suf.Length), out accion))
                return true;
        }
        return false;
    }

    /// <summary>Normaliza el texto (minúsculas, sin tildes, sin signos) y lo separa en palabras.</summary>
    public static List<string> Palabras(string texto)
    {
        string normal = CatalogoObjetos.Normalizar(texto);
        List<string> palabras = new List<string>();
        StringBuilder actual = new StringBuilder();
        foreach (char ch in normal)
        {
            if (char.IsLetterOrDigit(ch)) actual.Append(ch);
            else if (actual.Length > 0) { palabras.Add(actual.ToString()); actual.Clear(); }
        }
        if (actual.Length > 0) palabras.Add(actual.ToString());
        return palabras;
    }
}
