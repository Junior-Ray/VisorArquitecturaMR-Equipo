# Grupo 1 – Mejoras pendientes

Versión actual: funciona de punta a punta con la casa de 2 pisos y el edificio de 4 pisos de prueba, y con 3 casas
modernas reales descargadas de Poly Pizza (ver abajo).
Medido (Editor, semilla 12345), **una sola vez** al cargar el modelo:

| Modelo | Área de piso | Personas | Triángulos | Tiempo total |
|---|---|---|---|---|
| casa_prueba_2pisos | 1 026 m² | 30 (14 + 1 + 15) | 6 416 | 12 ms |
| edificio_prueba_4pisos | 1 267 m² | 30 (8 / 8 / 7 / 7) | 6 416 | 3 ms |
| Casa moderna (una sola malla) | 169 m² | 11 (jardín + planta baja) | 2 344 | 1 ms |
| Departamento moderno amoblado | 79 m² | 5 | 1 064 | 4 ms |
| Casa con interiores y escalera | 115 m² | 7 | 1 544 | 2 ms |

## Valores para ajustar

| Dónde | Valor | Por defecto | Efecto |
|---|---|---|---|
| `PersonasMaqueta` (Inspector) | `maximoPersonas` | 30 | Tope por edificio |
| `PersonasMaqueta` (Inspector) | `semilla` | 12345 | Misma semilla = misma demo |
| `BuscadorPuntosPersonas` | `PasoRejilla` | 1.5 m | Más chico = más candidatos, más rayos |
| `BuscadorPuntosPersonas` | `MaximoRayos` | 2500 | Tope de rayos en edificios grandes (el paso crece solo) |
| `BuscadorPuntosPersonas` | `AreaPorPersona` | 15 m² | Densidad |
| `BuscadorPuntosPersonas` | `SeparacionMinima` | 1.2 m | Distancia mínima entre personas |
| `BuscadorPuntosPersonas` | `ToleranciaLosa` | 0.3 m | Cuánto puede subir o bajar un punto respecto a la losa |
| `BuscadorPuntosPersonas` | `AlturaMaximaPlantaBaja` | 1.0 m | La superficie más baja de cada columna se acepta como planta baja si está a menos de esta altura sobre la base del modelo |

## Mejoras

1. **Modelos mejores.** Reemplazar las 5 figuras provisionales por modelos CC0 (Kenney *Mini Characters* / *Blocky Characters*,
   Quaternius *Ultimate Modular Men/Women*) o por siluetas 2D en PNG sobre un Quad.
   Basta con cambiar la lista de `CatalogoPersonas.asset`: 1.70 m, pivote en los pies, mirando a +Z, máx. ~2 000 triángulos,
   1 material compartido, sin collider. El código no cambia.
   Ojo: si se vuelve a ejecutar *Generar catálogo de prueba*, se reescribe la lista del catálogo.
2. **Más poses.** Sentadas (con banca o silla incluida en el prefab), grupos de 2–3 conversando (prefab más ancho:
   subir el radio de la cápsula o reservar varias celdas), personas con bicicleta o carrito.
3. **Animación (plus).** `Animator` con un clip *idle* en 1–2 figuras, `Culling Mode = Cull Completely`.
   Con muchas personas animadas, preferir *vertex animation* o animar solo las cercanas.
4. **Distribución más natural.** Hoy los candidatos salen de una rejilla regular, así que en maqueta se puede notar el alineado.
   Agregar un desplazamiento determinista dentro de cada celda (por ejemplo ±0.3 × paso, calculado a partir de la celda)
   y volver a correr *Visor → Grupo 1 → Probar buscador* (la prueba del muro supone la rejilla actual: moverla si hace falta).
5. **Reparto por área.** Hoy se reparte por turnos entre pisos: un piso pequeño recibe tantas personas como uno grande
   hasta que se queda sin puntos. Se puede ponderar por la cantidad de candidatos de cada piso.
6. **Personas en Modo Dron** si el equipo lo decide (cambiar la condición en `PersonasMaqueta.AlCambiarModo`).
   Ojo: en Peatón el Grupo 3 dibuja el minimapa; las personas no deberían aparecer ahí.
7. **Exterior.** Hoy solo se busca dentro de `LimitesModelo`. Si el .glb trae terreno, plazas o calles más allá del
   edificio, ampliar la caja o hacer una segunda rejilla solo a la altura de la planta baja.

## Limitaciones conocidas

- **Pedido al coordinador general (visor):** `DetectarNivelesYPlantaBaja` usa `Physics.RaycastAll`, que devuelve
  **un solo impacto por collider**. Cuando el .glb viene unido en una sola malla (muy común), el visor solo ve el techo y
  `NivelesEdificio` pierde los pisos superiores (la casa moderna de prueba da 1 nivel teniendo 2 plantas). El Grupo 1 ya
  lanza rayos sucesivos (`LanzarRayoSucesivo`) y encuentra esas losas, pero solo pone personas en las que coinciden
  con un nivel del visor. Propuesta: usar en el visor la misma técnica de rayos sucesivos. Afecta también al Grupo 3
  (barra de pisos).
- **Nivel mal detectado:** en la casa con interiores el visor tomó un escalón (1.51 m) como planta baja. El Grupo 1 lo
  compensa aceptando la superficie más baja de cada columna (cerca de la base), pero el índice `piso` sigue los niveles
  del visor.
- **Entrepisos y mezzanines:** `NivelesEdificio` solo detecta pisos separados más de 1.6 m (lo decide el visor). Una
  superficie a media altura que no sea un nivel no recibe personas.
- **Superficies cercanas a la losa:** con `ToleranciaLosa = 0.3 m` se aceptan umbrales, tarimas o veredas un poco más altas
  que la losa (en los .glb de prueba aparecen personas a +0.20 m en planta baja). Es correcto (están apoyadas), pero
  si se ve raro se puede bajar la tolerancia.
- **Escaleras:** casi todos los escalones se descartan (no coinciden con una losa o la cápsula choca con el siguiente),
  pero el primer o el último escalón puede aceptarse si está dentro de la tolerancia y hay espacio libre.
- **Muebles del Grupo 2:** se esquivan solo si ya existen cuando se buscan los puntos (al cargar el modelo la lista de
  muebles está vacía). La tecla P no vuelve a lanzar rayos, así que tampoco esquiva muebles nuevos.
- **Si el modelo termina de cargar estando en Maqueta** (raro: el visor vuelve a Peatón al cargar), la búsqueda espera a
  salir de la maqueta, porque ahí los colliders están apagados.
- La tecla **P** existe solo en el Editor. En las gafas no hay forma de regenerar (no hace falta para la demo).

## Modelos de prueba adicionales (no se suben a Git)

Casas modernas de [Poly Pizza](https://poly.pizza), reescaladas a tamaño real envolviendo la raíz del .glb en un nodo
con escala uniforme (los modelos de Poly vienen a ~1 m y el visor no los agranda). Se ponen en `Assets/StreamingAssets`
con nombres `zz_…` para que en el Editor queden en las teclas 3, 4 y 5. El `.gitignore` ya excluye esos .glb.

| Tecla | Archivo | Modelo (licencia) | Escala |
|---|---|---|---|
| 3 | `zz_moderna_1_casa.glb` | "Modern House" by henry ham, https://poly.pizza/m/d_k2teZePG6 (CC-BY 3.0) | × 16 |
| 4 | `zz_moderna_2_departamento.glb` | "Apartment 2" by Gabriele Romagnoli, https://poly.pizza/m/dtgO5dwwtkk (CC-BY 3.0) | × 6.4 |
| 5 | `zz_moderna_3_casa_interior.glb` | "House interior" by Gabriele Romagnoli, https://poly.pizza/m/AQQ2g0YE2D (CC-BY 3.0) | × 2.65 |

Si alguno se muestra en la demo o en un video, hay que citar al autor (CC-BY).
