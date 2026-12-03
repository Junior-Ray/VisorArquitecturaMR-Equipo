// ================================================================================================
// API DE SOLO LECTURA PARA LOS MÓDULOS NUEVOS (Grupos 1, 2 y 3)
// ------------------------------------------------------------------------------------------------
// Este archivo es una parte más de la clase "partial" VisorArquitecturaManager, por eso puede leer
// sus variables privadas (modeloCargado, enModoMaqueta, nivelesEdificio, etc.).
//
// REGLA DEL EQUIPO: ningún grupo modifica los 6 archivos originales del visor.
// Los módulos nuevos viven en Assets/Features/<Grupo>/ y solo LEEN el estado desde aquí.
// Si un grupo necesita algo más, lo pide al integrador y se agrega en ESTE archivo.
// ================================================================================================

using System.Collections.Generic;
using UnityEngine;

/// <summary>Modo actual del visor, calculado a partir de las banderas internas.</summary>
public enum ModoVisor { SinModelo, Peaton, Dron, Maqueta }

public partial class VisorArquitecturaManager
{
    private static VisorArquitecturaManager instanciaCache;

    /// <summary>Acceso global al visor (en la escena hay uno solo).</summary>
    public static VisorArquitecturaManager Instancia
    {
        get
        {
            if (instanciaCache == null) instanciaCache = FindFirstObjectByType<VisorArquitecturaManager>();
            return instanciaCache;
        }
    }

    /// <summary>true cuando el .glb ya se cargó, se optimizó y se detectaron sus pisos.</summary>
    public bool ModeloCargado => modeloCargado;

    /// <summary>Peatón 1:1, Dron, Maqueta AR o SinModelo.</summary>
    public ModoVisor ModoActual
    {
        get
        {
            if (!modeloCargado) return ModoVisor.SinModelo;
            if (enModoMaqueta) return ModoVisor.Maqueta;
            if (modoDron) return ModoVisor.Dron;
            return ModoVisor.Peaton;
        }
    }

    /// <summary>
    /// Raíz del edificio cargado. Todo lo que se cree como hijo de este Transform
    /// se escala/rota/mueve con la maqueta y se destruye solo al cargar otro .glb.
    /// </summary>
    public Transform ContenedorModelo => contenedorModelo != null ? contenedorModelo.transform : null;

    /// <summary>Caja que envuelve el edificio en coordenadas de mundo, a escala 1:1 (base en Y = 0).</summary>
    public Bounds LimitesModelo => limitesModeloOriginal;

    /// <summary>
    /// Pisos detectados automáticamente (ordenados de abajo hacia arriba), en coordenadas de mundo a escala 1:1.
    /// Cada punto está ~0.12 m por encima de la losa. NivelesEdificio.Count = cantidad de pisos.
    /// </summary>
    public IReadOnlyList<Vector3> NivelesEdificio => nivelesEdificio;

    /// <summary>XR Origin: su posición marca los pies del usuario.</summary>
    public Transform OrigenJugador => xrOrigin;

    /// <summary>Cámara del visor (cabeza del usuario). Su forward da la orientación (yaw).</summary>
    public Camera CamaraPrincipal => mainCamera;

    /// <summary>Escala actual de la maqueta (0.03 por defecto; el usuario la cambia con el stick).</summary>
    public float EscalaMaqueta => escalaMaquetaActual;

    /// <summary>Rayo del puntero derecho (o del mouse en el Editor) para colocar objetos.</summary>
    public Ray RayoPuntero => ObtenerRayoNativo();

    /// <summary>Muestra un mensaje en la barra de estado del menú y en la consola.</summary>
    public void MostrarMensaje(string mensaje) => ActualizarEstado(mensaje);
}
