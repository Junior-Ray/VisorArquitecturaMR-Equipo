# Visor Arquitectura MR – Funcionalidades nuevas

Resumen de lo que los tres grupos agregaron al visor original. Estado al 09/12/2026.

| Grupo | Funcionalidad | Se ve en | Carpeta |
|---|---|---|---|
| 1 | Personas en la maqueta | Modo Maqueta | `Assets/Features/PersonasMaqueta/` |
| 2 | Colocar objetos por botones, texto o voz | Modo Peatón | `Assets/Features/ObjetosDinamicos/` |
| 3 | Minimapa y barra de pisos | Modo Peatón | `Assets/Features/MinimapaPisos/` |

Los tres módulos se crean solos al dar Play: no hay que arrastrarlos a la escena. Leen el estado del
visor mediante eventos comunes (`Assets/Features/_Comun/`).

## Grupo 1 – Personas en la maqueta

**Para qué sirve:** al ver el edificio como maqueta cuesta imaginar su tamaño. Las figuras humanas
de 1,70 m dan la referencia de escala, como en una maqueta de arquitectura.

**Qué ve el usuario:** al pasar a Modo Maqueta aparecen personas de pie en los distintos pisos; al
volver a caminar desaparecen.

**Cómo funciona:**

1. **Al cargar el modelo** lanza una rejilla de rayos hacia abajo (cada 1,5 m) y guarda los puntos
   donde se puede estar de pie.
2. Un punto vale si es del edificio, la superficie es casi horizontal, coincide con un piso y cabe
   una persona. Así evita techos, escaleras, paredes y muebles.
3. **Elige** cuántas poner según el área (1 cada 15 m², máximo 30), repartidas entre pisos y
   separadas al menos 1,2 m.
4. **Genera** las figuras con modelo y giro al azar, sin colliders ni sombras para que no pesen.

La búsqueda se hace una sola vez y no consume nada por fotograma en las gafas. La misma semilla
repite la distribución, útil para una demostración; **P** genera otra.

## Grupo 2 – Colocar objetos

**Para qué sirve:** probar cómo quedaría la casa amoblada y comprobar si los muebles caben.

**Qué ve el usuario:** un panel abajo a la derecha con botones de objetos por pestaña. Al elegir uno,
aparece en el piso donde está apuntando, mirando hacia él, y un mensaje confirma lo que se hizo.

**Tres formas de pedirlo:**

| Forma | Cómo | Dónde funciona |
|---|---|---|
| Botones | Panel 3D (tecla **O** o clic del stick izquierdo) | Editor y gafas |
| Texto | **Enter** y escribir el comando | Solo Editor |
| Voz | **K** o botón Voz | Windows |

**Comandos:**

| Se dice | Resultado |
|---|---|
| "pon una silla", "ponme una cama", "silla" | Coloca el objeto |
| "gira", "dale la vuelta" | Gira 90° el último |
| "borra", "deshacer" | Quita el último |
| "borra todo", "limpiar" | Quita todos |
| "muestra cocina" | Cambia de pestaña |

**Cómo funciona:**

1. El texto se interpreta con reglas propias, sin IA ni internet: verbo + objeto, con sinónimos
   regionales ("refri", "velador", "tele").
2. El objeto se coloca solo sobre piso. Si choca con una pared u otro mueble, se acerca al usuario;
   si no hay espacio, avisa.
3. Los objetos colocados bloquean el paso, así que no se pueden atravesar caminando.
4. En Modo Maqueta no se colocan objetos nuevos, pero los ya puestos se ven.

**Catálogo ampliable:** los objetos descargables se bajan la primera vez que se piden, se verifica el
archivo y quedan guardados para usarlos sin conexión. Se agregan editando una lista, sin cambiar el
código.

Detalle: `Assets/Features/ObjetosDinamicos/GENERACION_OBJETOS.md`.

## Grupo 3 – Minimapa y barra de pisos

**Para qué sirve:** dentro de un edificio de varios pisos es fácil desorientarse.

**Qué ve el usuario:** mientras camina, abajo a la izquierda tiene un plano del piso donde está, una
flecha con su posición y una barra numerada con el piso resaltado.

**Cómo funciona:**

1. **Al cargar el modelo** detecta cuántos pisos hay y el área que ocupa el edificio.
2. **Seguimiento:** 10 veces por segundo calcula posición, dirección y piso. El piso cambia solo si
   el nuevo se mantiene 0,3 s.
3. **Minimapa:** una cámara cenital se ubica entre el piso actual y el de arriba, y así "corta" el
   techo y muestra el interior en planta. El norte queda fijo.
4. **Barra:** crea un segmento por piso, con la planta baja abajo.
5. **Visibilidad:** solo aparece al caminar y se dibuja por encima de las paredes cercanas para que
   no lo tapen.

La cámara del mapa usa baja resolución (256 × 256), sin sombras, para no afectar el rendimiento.

## Cómo probarlo en el Editor

1. Abrir la escena `Assets/_Recovery/0 (1).unity`, dar **Play** y hacer clic en la pestaña Game.
2. Presionar **1** para cargar un modelo de prueba.

| Tecla | Acción |
|---|---|
| WASD y clic derecho + ratón | Caminar y mirar (aquí se ve el minimapa) |
| **N** | Siguiente piso |
| **M** | Maqueta (aquí se ven las personas) |
| **V** | Modo Dron |
| **TAB** | Menú |
| **O** | Mostrar u ocultar el panel de objetos |
| **Enter** | Escribir un comando |
| **K** | Voz |
| **P** | Redistribuir personas |

## Pendientes y limitaciones

**General**

- Falta probar en las gafas la descarga de objetos.
- Los objetos agregados al catálogo el 09/12 aún no se revisaron en 3D dentro de Unity.

**Grupo 1**

- Las figuras de personas son provisionales.
- Si el modelo viene unido en una sola malla, el visor puede no reconocer los pisos superiores
  (afecta también al Grupo 3).

**Grupo 2**

- Un objeto por pedido; borrar y girar afectan solo al último.
- No se pueden mover objetos ni guardar la distribución.
- La voz funciona en Windows, no en las gafas.
- La descarga en las gafas requiere publicar el catálogo y cambiar `urlManifiesto`.
