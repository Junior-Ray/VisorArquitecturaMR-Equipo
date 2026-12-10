# Visor Arquitectura MR – Guía de inicio y funcionalidades

Estado al 10/12/2026. Para quien abre el proyecto por primera vez.

- [1. Qué es](#1-qué-es)
- [2. Abrirlo por primera vez](#2-abrirlo-por-primera-vez)
- [3. Funcionalidades generales](#3-funcionalidades-generales)
- [4. Controles](#4-controles)
- [5. Funcionalidades nuevas](#5-funcionalidades-nuevas)
- [6. Pendientes y limitaciones](#6-pendientes-y-limitaciones)

## 1. Qué es

Una aplicación para **recorrer proyectos de arquitectura en realidad virtual y mixta**. Carga el
modelo 3D de un edificio (`.glb`) y permite caminarlo a tamaño real, volar sobre él o verlo como una
maqueta sobre la mesa. Está hecha en Unity para gafas Meta Quest, y se puede probar sin gafas en el
Editor.

Trabaja junto a [Portal Arquitectura XR](https://github.com/DahGhoul/PortalArquitecturaXR), un
programa de PC que envía los modelos a las gafas por Wi-Fi.

## 2. Abrirlo por primera vez

### Requisitos

- Unity **6000.3.26f1**. Para generar la app de las gafas, además **Android Build Support**
  (con OpenJDK, SDK y NDK).
- Git y Git LFS.

### Pasos

1. Clonar el repositorio del equipo:

   ```
   git lfs install
   git clone https://github.com/Junior-Ray/VisorArquitecturaMR-Equipo.git
   ```

2. En Unity Hub: **Add → Add project from disk** y elegir la carpeta. La primera vez tarda varios
   minutos.
3. Abrir la escena `Assets/_Recovery/0 (1).unity`.
4. Dar **Play** y **hacer clic dentro de la pestaña Game** (si no, el teclado no responde).
5. Presionar **1** para cargar la casa de 2 pisos, o **2** para el edificio de 4 pisos.

### Primer recorrido sugerido

1. Caminar con **WASD** y mirar con clic derecho + ratón. Abajo a la izquierda está el minimapa.
2. Presionar **N** para subir de piso.
3. Presionar **O** y colocar un mueble desde el panel.
4. Presionar **M** para ver la maqueta con personas, y **M** otra vez para volver.
5. Presionar **V** para volar sobre el edificio.

### Si algo no funciona

| Problema | Qué revisar |
|---|---|
| Las teclas no responden | Hacer clic dentro de la pestaña Game |
| **1** no carga nada | Que esté abierta la escena correcta y que `Assets/StreamingAssets` tenga los `.glb` |
| Faltan imágenes o sonidos del proyecto | Ejecutar `git lfs pull` |
| No aparecen las personas | Solo se ven en Modo Maqueta |
| No aparece el minimapa | Solo se ve caminando |

## 3. Funcionalidades generales

Son las que ya traía el visor.

### Modos de recorrido

| Modo | Qué permite |
|---|---|
| **Peatón** | Caminar a escala 1:1, chocando con paredes y subiendo escalones de hasta 40 cm |
| **Dron** | Volar libremente alrededor y dentro del edificio |
| **Maqueta** | Ver el edificio en pequeño sobre el entorno real, y moverlo, girarlo o escalarlo |

También permite saltar de un piso a otro.

### Carga de modelos

- Detecta la PC con el Portal en la misma red Wi-Fi, o se vincula con un **PIN de 4 dígitos**.
- Los proyectos descargados quedan guardados para verlos sin conexión.
- En el Editor se cargan desde `Assets/StreamingAssets` con las teclas **1** a **9**.

### Materiales y menú

- Ajusta al cargar los materiales para que vidrios, vegetación y superficies se vean bien.
- Tiene un menú flotante en 3D que se maneja apuntando con el mando.

## 4. Controles

### Editor (sin gafas)

| Tecla | Acción |
|---|---|
| **1** a **9** | Cargar un modelo |
| **WASD** | Caminar o volar |
| Clic derecho + ratón | Mirar |
| **E** o espacio / **Q** o **C** | Subir / bajar en Modo Dron |
| **N** | Siguiente piso |
| **M** | Modo Maqueta |
| **V** | Modo Dron |
| **TAB** | Menú |
| **O** | Panel de objetos |
| **Enter** | Escribir un comando |
| **K** | Voz |
| **P** | Redistribuir personas |

### Gafas Meta Quest

| Control | Peatón | Dron | Maqueta |
|---|---|---|---|
| Stick izquierdo | Caminar | Volar en horizontal | Mover la maqueta |
| Stick derecho, lados | Girar | Girar | Girar la maqueta |
| Stick derecho, arriba/abajo | – | Subir o bajar | Agrandar o reducir |
| Gatillo o agarre | Usar el menú | Usar el menú | Agarrar la maqueta |
| Botón **Y** | Menú | Menú | Menú |
| Botón **X** | Ir a Maqueta | Ir a Maqueta | Volver a 1:1 |
| Botón **A** | Ir a Dron | Volver a Peatón | – |
| Botón **B** | Siguiente piso | Siguiente piso | – |
| Clic del stick izquierdo | Panel de objetos | Panel de objetos | – |

## 5. Funcionalidades nuevas

Las agregaron tres grupos sobre el visor original.

| Grupo | Funcionalidad | Se ve en | Carpeta |
|---|---|---|---|
| 1 | Personas en la maqueta | Modo Maqueta | `Assets/Features/PersonasMaqueta/` |
| 2 | Colocar objetos por botones, texto o voz | Modo Peatón | `Assets/Features/ObjetosDinamicos/` |
| 3 | Minimapa y barra de pisos | Modo Peatón | `Assets/Features/MinimapaPisos/` |

Los tres módulos se crean solos al dar Play: no hay que arrastrarlos a la escena. Leen el estado del
visor mediante eventos comunes (`Assets/Features/_Comun/`).

### Grupo 1 – Personas en la maqueta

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

### Grupo 2 – Colocar objetos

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

### Grupo 3 – Minimapa y barra de pisos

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

## 6. Pendientes y limitaciones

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
- La descarga usa el catálogo publicado en la rama `develop`; hay que recompilar la app y probarla en las gafas.
