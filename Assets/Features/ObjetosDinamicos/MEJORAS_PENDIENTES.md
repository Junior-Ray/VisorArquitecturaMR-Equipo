# Grupo 2 – Mejoras pendientes

Versión actual: funciona de punta a punta en el Editor (botones, texto con Enter y voz en Windows)
y con el mando en las gafas (botones del panel). Esta lista es para el equipo.

## Objetos y catálogo (Integrante 1)
- [x] Catálogo híbrido (local + remoto con caché): ver **`CATALOGO_HIBRIDO.md`** para el detalle,
      cómo agregar modelos con `Remoto~/herramientas/normalizar.mjs` y dónde publicar.
- [ ] Reemplazar los prefabs provisionales (primitivas) por modelos CC0, por ejemplo Kenney Furniture Kit.
      Basta con cambiar el campo `prefab` de la entrada en `Resources/ObjetosDinamicos/CatalogoObjetos.asset`.
      Reglas: pivote en la base, frente hacia +Z, ~1 500 triángulos máx., un `BoxCollider` en la raíz.
      Si se vuelve a ejecutar el generador, **no** pisa las entradas cuyo prefab ya no sea el provisional.
- [ ] Más objetos (puerta, ventana, alfombra, inodoro, refrigeradora, televisor…) y más sinónimos
      regionales (velador, ropero, closet, butaca…). El panel agrega los botones solo y pagina de 8 en 8.
- [ ] Unir las piezas de cada prefab en una sola malla para bajar draw calls en la Quest.
- [ ] Revisar la cantidad de triángulos por objeto para la presentación (la planta es la más pesada: ~930).

## Intérprete (Integrante 2)
- [ ] Cantidades: «dos sillas», «tres plantas» (hoy se coloca una sola; «dos» se ignora).
- [ ] Borrar un objeto concreto: «borra la mesa» → hoy borra el último colocado, sea cual sea.
- [ ] Posiciones relativas: «pon una silla junto a la mesa», «a la izquierda».
- [ ] Tolerancia a errores de dictado (distancia de edición: «sia» → «silla»).
- [ ] Si hace falta algo más flexible: un LLM o Wit.ai detrás de `EjecutarTexto`, idealmente con un
      pequeño servidor que guarde el token (nunca dentro del APK).

## Colocación (Integrante 3)
- [ ] Mover un objeto ya colocado (agarrarlo con el gatillo y arrastrarlo por el piso).
- [ ] Escalar (útil si el modelo nuevo no viene a escala real).
- [ ] Vista previa fantasma antes de confirmar la posición.
- [ ] Girar en pasos más finos (hoy 90°, configurable en `ObjetosDinamicos.gradosGiro`).
- [ ] Al girar no se revisa si el objeto queda dentro de una pared.
- [ ] Guardar/cargar la distribución de objetos por modelo (JSON en `persistentDataPath`).

## Panel y texto (Integrante 5)
- [ ] Teclado virtual en VR: sample **Spatial Keyboard** del XR Interaction Toolkit
      (Package Manager → XR Interaction Toolkit → Samples) conectado a `EjecutarTexto`.
- [ ] Ajustar `posicionLocal` y `escala` del panel probando en las gafas (Inspector de
      `Modulo_ObjetosDinamicos` → `PanelObjetos` durante el Play).
- [ ] Iconos en los botones en lugar de solo texto.

## Voz (Integrante 4)
- [ ] Voz en Quest: **Meta Voice SDK + Wit.ai** (cuenta de Wit.ai, token, internet en las gafas,
      español en vista previa). Implementar un componente con `IFuenteVoz` que se registre con
      `ObjetosDinamicos.Instancia.RegistrarFuenteVoz(this)`; el panel mostrará el botón Voz solo.
- [ ] Botón del mando para hablar (mantener presionado) cuando exista voz en Quest.

## Limitaciones conocidas
- La consola de texto (Enter) solo existe en el Editor.
- Voz en Windows: por defecto modo **Comandos** (`GrammarRecognizer` con `GramaticaComandos`,
  reconocedor local es-ES, sin internet). Solo entiende frases de comando («pon una silla»).
  El modo **Dictado** (`DictationRecognizer`, texto libre) queda como opción en el Inspector:
  necesita «Reconocimiento de voz en línea» e internet, y en Windows 11 build 26300 arrancaba
  pero no entregaba resultados.
- Los objetos colocados están en la capa `Ignore Raycast`: bloquean el paso pero el visor no los
  usa como escalón (el usuario no se sube a una mesa) y el puntero del visor los atraviesa.
- En Modo Maqueta no se coloca (el visor apaga los colliders del edificio); los objetos sí se ven.
- Si el rayo toca primero una pared, no se busca piso detrás de ella: se usa el plan B
  (frente al usuario, antes de la pared).
- El panel sincroniza la física (`Physics.SyncTransforms`) cada frame mientras está visible, para que
  sus botones sigan a la cámara sin retraso. Si se nota en el perfilador, hacer el clic por
  intersección rayo-plano en lugar de colliders.
- El id y la etiqueta de un objeto ganan sobre los sinónimos de otro; entre dos sinónimos iguales, gana la entrada que aparece primero.
