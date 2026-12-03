// GRUPO 2 – Integrante 2: Intérprete de comandos
// ------------------------------------------------------------------------------------------------
// CONTRATO: Interpretar(texto, catalogo) → Comando. La UI y la voz terminan aquí.
//
// Pasos sugeridos (ver Docs/Equipo/Grupo2_ObjetosDinamicos.md):
//   1. Minúsculas, sin tildes, sin signos.
//   2. Quitar artículos y relleno: un, una, el, la, por favor...
//   3. Verbo → acción: colocar/poner/agregar/añadir → Colocar;
//      eliminar/borrar/quitar + "ultimo" → EliminarUltimo; + "todo" → EliminarTodo;
//      girar/rotar → Rotar.
//   4. Objeto con catalogo.Buscar(palabra).
// Probar con una lista de 20 frases y su resultado esperado.
// ------------------------------------------------------------------------------------------------

public enum AccionComando { Desconocido, Colocar, EliminarUltimo, EliminarTodo, Rotar }

public struct Comando
{
    public AccionComando accion;
    public string idObjeto;       // vacío si la acción no usa objeto
    public string textoOriginal;
}

public static class InterpreteComandos
{
    public static Comando Interpretar(string texto, CatalogoObjetos catalogo)
    {
        Comando c = new Comando
        {
            accion = AccionComando.Desconocido,
            idObjeto = "",
            textoOriginal = texto
        };

        if (string.IsNullOrWhiteSpace(texto)) return c;

        // TODO (Integrante 2): implementar normalización y reconocimiento.

        return c;
    }
}
