// GRUPO 2 – Integrante 2: Intérprete de comandos
// ------------------------------------------------------------------------------------------------
// CONTRATO: Interpretar(texto, catalogo) → Comando. La UI y la voz terminan aquí.
//
// Funcionamiento:
//   1. Minúsculas, sin tildes, sin signos de puntuación, espacios simples.
//   2. Se separan las palabras y se quita el relleno (un, una, el, la, por favor, eh...).
//   3. La primera palabra que sea verbo decide la acción (diccionario Verbos).
//      Borrar + "todo/todos/todas" → EliminarTodo; borrar sin más, o "deshacer" → EliminarUltimo.
//   4. El objeto es la primera palabra que el catálogo reconoce (id, sinónimo o plural).
//      Si no hay verbo pero sí objeto ("silla") → Colocar.
// Para ampliar: agregar palabras a Verbos o Relleno; los objetos nuevos van en el catálogo.
// Pruebas: menú Visor → Grupo 2 → Probar intérprete (Editor/PruebasInterprete.cs).
// ------------------------------------------------------------------------------------------------
using System.Collections.Generic;
using System.Text;

public enum AccionComando { Desconocido, Colocar, EliminarUltimo, EliminarTodo, Rotar }

public struct Comando
{
    public AccionComando accion;
    public string idObjeto;       // vacío si la acción no usa objeto
    public string textoOriginal;
}

public static class InterpreteComandos
{
    // Verbo "borrar" genérico: se resuelve a EliminarUltimo o EliminarTodo según el resto de la frase.
    private const AccionComando Borrar = (AccionComando)(-1);

    /// <summary>Verbos reconocidos (ya normalizados: sin tildes, ñ → n), en infinitivo, imperativo y subjuntivo.</summary>
    private static readonly Dictionary<string, AccionComando> Verbos = new Dictionary<string, AccionComando>
    {
        { "colocar", AccionComando.Colocar }, { "coloca", AccionComando.Colocar }, { "coloque", AccionComando.Colocar }, { "coloques", AccionComando.Colocar },
        { "poner", AccionComando.Colocar }, { "pon", AccionComando.Colocar }, { "ponga", AccionComando.Colocar }, { "pongas", AccionComando.Colocar },
        { "agregar", AccionComando.Colocar }, { "agrega", AccionComando.Colocar }, { "agregue", AccionComando.Colocar }, { "agregues", AccionComando.Colocar },
        { "anadir", AccionComando.Colocar }, { "anade", AccionComando.Colocar }, { "anada", AccionComando.Colocar }, { "anadas", AccionComando.Colocar },
        { "insertar", AccionComando.Colocar }, { "inserta", AccionComando.Colocar }, { "inserte", AccionComando.Colocar },
        { "crear", AccionComando.Colocar }, { "crea", AccionComando.Colocar }, { "cree", AccionComando.Colocar },

        { "eliminar", Borrar }, { "elimina", Borrar }, { "elimine", Borrar },
        { "borrar", Borrar }, { "borra", Borrar }, { "borre", Borrar },
        { "quitar", Borrar }, { "quita", Borrar }, { "quite", Borrar },
        { "sacar", Borrar }, { "saca", Borrar }, { "saque", Borrar },
        { "deshacer", AccionComando.EliminarUltimo }, { "deshaz", AccionComando.EliminarUltimo },

        { "girar", AccionComando.Rotar }, { "gira", AccionComando.Rotar }, { "gire", AccionComando.Rotar },
        { "rotar", AccionComando.Rotar }, { "rota", AccionComando.Rotar }, { "rote", AccionComando.Rotar },
        { "voltear", AccionComando.Rotar }, { "voltea", AccionComando.Rotar }, { "voltee", AccionComando.Rotar },
    };

    private static readonly HashSet<string> Relleno = new HashSet<string>
    {
        "un", "una", "unos", "unas", "el", "la", "los", "las", "lo", "por", "favor", "quiero", "quisiera",
        "puedes", "podrias", "me", "aqui", "ahi", "alli", "eh", "este", "esta", "que", "de", "del", "al", "en", "y"
    };

    private static readonly HashSet<string> MarcasTodo = new HashSet<string> { "todo", "todos", "todas" };
    private static readonly HashSet<string> MarcasUltimo = new HashSet<string> { "ultimo", "ultima" };

    public static Comando Interpretar(string texto, CatalogoObjetos catalogo)
    {
        Comando c = new Comando
        {
            accion = AccionComando.Desconocido,
            idObjeto = "",
            textoOriginal = texto
        };

        if (string.IsNullOrWhiteSpace(texto)) return c;

        bool hayVerbo = false;
        AccionComando verbo = AccionComando.Desconocido;
        bool todo = false;
        bool ultimo = false;

        foreach (string palabra in Palabras(texto))
        {
            if (Relleno.Contains(palabra)) continue;

            if (!hayVerbo && Verbos.TryGetValue(palabra, out AccionComando v)) { verbo = v; hayVerbo = true; continue; }
            if (MarcasTodo.Contains(palabra)) { todo = true; continue; }
            if (MarcasUltimo.Contains(palabra)) { ultimo = true; continue; }

            if (c.idObjeto.Length == 0 && catalogo != null)
            {
                EntradaObjeto e = catalogo.Buscar(palabra);
                if (e != null) c.idObjeto = e.id;
            }
        }

        if (!hayVerbo)
        {
            // "silla" → colocar silla. "ultimo" o "todo" solos no bastan.
            if (c.idObjeto.Length > 0) c.accion = AccionComando.Colocar;
        }
        else if (verbo == Borrar)
        {
            c.accion = todo ? AccionComando.EliminarTodo : AccionComando.EliminarUltimo;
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

        // Las acciones de borrado no llevan objeto (se borra el último, sea cual sea).
        if (c.accion == AccionComando.EliminarUltimo || c.accion == AccionComando.EliminarTodo) c.idObjeto = "";
        if (c.accion == AccionComando.Desconocido) c.idObjeto = "";
        return c;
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
