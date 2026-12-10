# Grupo 1 – Mejoras pendientes

Versión actual: funciona de punta a punta con la casa de 2 pisos y el edificio de 4 pisos de prueba.
Medido (Editor, semilla 12345): 30 personas en ambos .glb, unos 6 400 triángulos, 3 materiales, búsqueda de 1 a 4 ms
y generación total de 2 a 20 ms, **una sola vez** al cargar el modelo.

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
