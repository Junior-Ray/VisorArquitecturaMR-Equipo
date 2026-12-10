// GRUPO 2 – Integrante 4: contrato de cualquier entrada de voz
// ------------------------------------------------------------------------------------------------
// El panel solo conoce esta interfaz. Hoy la implementa VozEditor (DictationRecognizer, Windows);
// para la Quest basta con otro componente (p. ej. Meta Voice SDK + Wit.ai) que la implemente,
// llame ObjetosDinamicos.Instancia.RegistrarFuenteVoz(this) en Awake y, al reconocer una frase,
// ObjetosDinamicos.Instancia.EjecutarTexto(frase). No hay que tocar el panel.
// ------------------------------------------------------------------------------------------------

public interface IFuenteVoz
{
    /// <summary>true si en esta plataforma se puede escuchar (el panel muestra el botón Voz).</summary>
    bool Disponible { get; }

    /// <summary>true mientras está escuchando (el botón dice "Detener").</summary>
    bool Escuchando { get; }

    /// <summary>Empieza o detiene la escucha.</summary>
    void Alternar();
}
