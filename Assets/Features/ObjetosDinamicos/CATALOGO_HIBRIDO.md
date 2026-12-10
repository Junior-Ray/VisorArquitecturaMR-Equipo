# Grupo 2 – Catálogo híbrido de modelos

**Decisión:** los objetos que se pueden colocar salen de un **catálogo propio y curado**.
Una parte viene **dentro del APK** (funciona sin internet) y otra se **descarga bajo demanda**
desde un manifiesto JSON en un hosting estático. Las APIs de internet (Sketchfab, Poly Pizza…)
y las herramientas de IA (texto a 3D) son **fuentes para llenar el catálogo**, nunca algo que
las gafas consulten en vivo.

---

## 1. Por qué así

| Opción | Problema principal | Veredicto |
|---|---|---|
| Las gafas consultan una API de modelos en vivo | Cada modelo viene distinto (centímetros, pivote al centro, de espaldas, 50 000 triángulos). Licencias mezcladas. Si la API cambia o cierra (como Google Poly en 2021), la app se rompe. La API key queda dentro del APK. Hay que esperar cada descarga. | ❌ |
| Servidor propio con lógica (backend) | Mantenimiento, costo y despliegue para algo que hoy no necesita lógica. | ⏳ Más adelante, solo si hace falta búsqueda, IA o subida de modelos por usuarios |
| **Catálogo propio en archivos estáticos + base en el APK** | Hay que normalizar cada modelo una vez (está automatizado). | ✅ **Elegida** |

«Servidor propio» aquí **no** es un backend: son archivos estáticos (`catalogo.json` + `.glb`)
en cualquier hosting. Hoy sirve el propio repositorio de GitHub (es público).

## 2. Cómo funciona

```
 APK (Resources)                        Hosting estático (GitHub, R2, Firebase…)
 CatalogoObjetos.asset ──┐              catalogo.json ── modelos/velador.glb …
 8 prefabs locales       │                    │
                         ▼                    ▼ (al iniciar, si hay urlManifiesto)
              ObjetosDinamicos: copia del catálogo en memoria + FUSIÓN del manifiesto
                         │      (lo local tiene prioridad; lo remoto solo agrega)
                         ▼
        Panel (un botón por objeto, se rearma solo) · Intérprete (id + sinónimos)
                         │
          «pon un velador»│
                         ▼
   ¿tiene prefab? ── sí ──────────────────────────────► ColocadorObjetos.Colocar
          │ no (remoto)                                        ▲
          ▼                                                    │
   CatalogoRemoto.PrepararAsync:                               │
   ¿está en caché? ─ no → descarga .glb → verifica SHA-256 → guarda en persistentDataPath
          │ sí                                                 │
          ▼                                                    │
   glTFast (el mismo cargador del visor) → plantilla inactiva ─┘
   + red de seguridad: pivote en la base, sin sombras, BoxCollider
```

- **Sin conexión:** se usa el último `catalogo.json` descargado y los `.glb` que ya estén en
  caché. Los objetos locales funcionan siempre.
- **Actualizar un modelo:** se cambia el `.glb` y su `sha256` en el manifiesto. Las gafas ven
  otro hash, descargan la versión nueva y borran la vieja.
- **Sin recompilar:** los objetos nuevos aparecen en el panel y el intérprete los reconoce por
  su id y sus sinónimos. Solo hay que publicar el manifiesto.
- **Créditos:** si la licencia no es CC0 (por ejemplo CC-BY), el mensaje dice
  «Se colocó: X (Autor · CC-BY 4.0)».
- **¿Cuándo se descarga qué?** El `catalogo.json` (nombres, sinónimos, categorías; pocos KB) se
  descarga **al iniciar**, así que el panel y la voz conocen todos los objetos desde el principio.
  El `.glb` de un objeto se descarga **la primera vez que se coloca** (botón, texto o voz) y desde
  ahí queda en caché.

### Categorías (pestañas del panel)

Cada objeto tiene `categoria` (id) y el catálogo define las pestañas (`categorias`: id, etiqueta,
sinónimos, orden). El panel muestra **Todas** + las categorías que tienen objetos, y debajo la
rejilla de la pestaña elegida (con páginas si no cabe). Por voz o texto: «muestra cocina»,
«abre baño», «ver dormitorio», «muestra todo». Colocar no depende de la pestaña: «pon una cama»
funciona desde cualquiera.

| id | Pestaña | Sinónimos para «muestra …» |
|---|---|---|
| sala | Sala | salas, living, estar, recibidor |
| comedor | Comedor | comedores |
| dormitorio | Dormitorio | cuarto, habitación, recámara, alcoba |
| cocina | Cocina | cocinas |
| bano | Baño | baños, servicio |
| oficina | Oficina | estudio, despacho, trabajo |
| exterior | Exterior | jardín, patio, terraza, afuera |
| iluminacion | Iluminación | luces |
| decoracion | Decoración | adornos, decorado |
| otros | Otros | (objetos sin categoría) |

Se definen en `Editor/GeneradorCatalogoObjetos.cs` (`Categorias`) y viajan también en el
manifiesto, así que se pueden agregar categorías sin recompilar.

### Vocabulario

- **Nombres de hasta 3 palabras:** «mesa de centro», «silla de oficina», «lámpara de pie». Se
  buscan antes que las palabras sueltas, así que «pon una mesa de centro» no coloca una «mesa».
- **Pronombres pegados al verbo:** «colócame», «ponme», «agrégame», «quítalo», «bórralo»,
  «gíralo», «dale la vuelta».
- **Más verbos:** meter, ubicar, instalar, traer, dar («dame un catre»), remover, retirar,
  limpiar/vaciar (= borrar todo), anular, voltear, mostrar/ver/abrir/cambiar a.
- **Formas habladas:** «me pones una mesa», «vamos a poner…», «hay que poner…», «pongamos…»,
  «oye», «porfa», «otra silla».
- **Sinónimos regionales:** refri, nevera, heladera; wáter, retrete; clóset, ropero, placard;
  velador, nochero, buró; tele, tv; foco, farol; catre; silleta; mesón…

## 3. Formato de `catalogo.json`

```json
{
  "version": 1,
  "objetos": [
    {
      "id": "velador",
      "etiqueta": "Velador",
      "sinonimos": ["veladores", "mesita", "mesitas", "buró"],
      "url": "modelos/velador.glb",
      "sha256": "44b75a12…",
      "bytes": 4336,
      "triangulos": 36,
      "escala": 1.0,
      "rotacionY": 0.0,
      "licencia": "CC0",
      "autor": "Grupo 2 (provisional)",
      "fuente": "Unity: primitivas"
    }
  ]
}
```

| Campo | Para qué |
|---|---|
| `id` | Minúsculas, sin tildes, una palabra. Si ya existe en el APK, se usa el prefab local y solo se suman los sinónimos |
| `categoria` | id de la pestaña (sala, dormitorio, cocina…). Vacío = «Otros» |
| `sinonimos` | Hasta **3 palabras** cada uno («mesa de noche»). Los plurales con `-s`, `-es` y `-ces` de una palabra ya se reconocen solos |
| `url` | Absoluta (`https://…`) o relativa a la ubicación de `catalogo.json` |
| `sha256` | Si cambia, se vuelve a descargar. Si no coincide con el archivo descargado, se rechaza |
| `escala`, `rotacionY` | Corrección rápida sin volver a subir el `.glb` (lo ideal es dejar `1` y `0` y corregir con la herramienta) |
| `licencia`, `autor`, `fuente` | Obligatorios en la práctica: no se publica nada sin licencia clara |

## 4. Agregar modelos externos

### Muchos a la vez (recomendado): planilla CSV

`Remoto~/herramientas/modelos_kenney.csv` ya trae 27 objetos del **Furniture Kit de Kenney**
(CC0) con id, nombre, categoría, alto real y sinónimos:

```bash
cd Assets/Features/ObjetosDinamicos/Remoto~/herramientas
npm install                       # una sola vez (requiere Node 18+)
node lote.mjs modelos_kenney.csv --carpeta "C:/Descargas/kenney_furniture-kit/Models/GLTF format" \
     --licencia CC0 --autor Kenney --fuente "Kenney Furniture Kit"
```

- Columnas: `archivo, id, etiqueta, categoria, altura, largo, rotar, sinonimos` (más
  `licencia, autor, fuente` opcionales por fila). Sinónimos separados por `|`.
- `altura` = alto real en metros; `largo` = lado horizontal mayor (para alfombras); `rotar` =
  grados si el modelo sale de espaldas (luego `--solo <id>` para rehacer solo ese).
- Las filas cuyo archivo no existe se saltan con aviso; al final hay un resumen.
- Para **reemplazar** un provisional (silla, mesa, sofa…) usen su mismo id y quiten el prefab de
  esa entrada en `CatalogoObjetos.asset` (mientras tenga prefab, el local gana).

### Uno por uno

**Fuentes recomendadas (CC0, low-poly):** [Kenney](https://kenney.nl/assets) (Furniture Kit),
[Quaternius](https://quaternius.com) y [Poly Pizza](https://poly.pizza) filtrando **solo CC0**.

```bash
cd Assets/Features/ObjetosDinamicos/Remoto~/herramientas
npm install                       # una sola vez (requiere Node 18+)

node normalizar.mjs ~/Descargas/bedsideTable.glb --id velador --altura 0.55 --categoria dormitorio \
     --etiqueta "Velador" --sinonimos "veladores,mesita,mesa de noche" \
     --licencia CC0 --autor "Kenney" --fuente "Kenney Furniture Kit"
```

La herramienta:
1. escala a metros (`--altura` es el alto real; o `--escala` con un factor);
2. gira en Y con `--rotar` si el frente no mira a +Z (prueben `180`, `90` o `-90`);
3. simplifica con meshoptimizer si pasa de `--max-tris` (1 500 por defecto);
4. reduce las texturas a `--textura` px (1 024 por defecto) si está instalado `sharp`;
5. limpia el archivo, deja el **pivote en la base, centrado**, y escribe `modelos/<id>.glb`;
6. agrega o actualiza la entrada en `catalogo.json` con SHA-256, bytes y triángulos.

Después: probar en el Editor (sección 6), hacer commit de `Remoto~/` y push.

### Búsqueda automática en Poly Pizza: `buscar.mjs`

Lee `lista_objetos.csv`, busca cada objeto en Poly Pizza, lo descarga, lo normaliza y lo agrega al
catálogo. Necesita una clave gratuita (<https://poly.pizza/settings/api>) en la variable
`POLYPIZZA_KEY`; **no se guarda en el repositorio**.

```powershell
cd "Assets/Features/ObjetosDinamicos/Remoto~/herramientas"
$env:POLYPIZZA_KEY = "tu_clave"
node buscar.mjs lista_objetos.csv --previsualizar   # ver candidatos
node buscar.mjs lista_objetos.csv                   # agregar
```

- `busqueda` va en inglés y `altura` (o `largo`) es la medida real en metros.
- Para elegir otro candidato, copiar su ID en la columna `modelo` y correr con `--reemplazar --solo <id>`.
- Solo CC0 por defecto; `--permitir-ccby` admite CC-BY (la app muestra el crédito).
- Probado con un servidor simulado; **falta probarlo con una clave real**.

**Objetos hechos en Unity:** el menú **Visor → Grupo 2 → Generar catálogo remoto de ejemplo**
arma objetos con primitivas y los exporta con `Editor/EscritorGLB.cs`: una malla con una
sub-malla por material, que pasa el validador oficial de Khronos sin errores. Hoy genera 12
objetos que **no** vienen en el APK: velador, ropero, cómoda, televisor, alfombra, escritorio,
refrigeradora, estufa, taburete, inodoro, lavatorio y espejo.

## 5. Dónde se publica (`urlManifiesto`)

Se configura en `Resources/ObjetosDinamicos/CatalogoObjetos.asset` → **Catálogo remoto**.

| Dónde se prueba | Valor de `urlManifiesto` |
|---|---|
| Editor (cualquier PC del equipo) | `Assets/Features/ObjetosDinamicos/Remoto~/catalogo.json` (valor actual: ruta relativa al proyecto) |
| Gafas, con el repo de GitHub como hosting | `https://raw.githubusercontent.com/Junior-Ray/VisorArquitecturaMR-Equipo/develop/Assets/Features/ObjetosDinamicos/Remoto~/catalogo.json` (funciona después de unir la rama a `develop`) |
| Gafas, con un hosting propio | `https://<su-hosting>/catalogo.json` (Cloudflare R2, Firebase Storage, Supabase Storage, GitHub Pages…) |

Notas:
- `raw.githubusercontent.com` guarda en caché unos 5 minutos: un cambio recién subido puede
  tardar en verse.
- En las gafas una ruta relativa se busca en `persistentDataPath`, lo que sirve para pruebas
  con `adb push`.
- Vacío = solo el catálogo local (la app funciona igual).

## 6. Pruebas

| Qué | Cómo | Resultado actual |
|---|---|---|
| Manifiesto, fusión, intérprete, descarga, SHA-256, caché, glTFast, sin conexión | Menú **Visor → Grupo 2 → Probar catálogo remoto**. En batch, **sin** `-quit`: `Unity.exe -batchmode -nographics -projectPath . -executeMethod PruebasCatalogoRemoto.Ejecutar -logFile g2_remoto.log` | 20/20 |
| Intérprete (sigue igual) | **Visor → Grupo 2 → Probar intérprete** | 43/43 |
| `.glb` válidos | Validador de Khronos (`gltf-validator`) | 0 errores, 0 avisos |
| Herramienta Node | Modelo en cm, girado y desplazado → 0,45 × 0,5 × 0,43 m con pivote en la base; malla de 20 000 → 1 499 triángulos | OK |

**En Play (pendiente de confirmar por el equipo):** **1** → el panel muestra también Velador,
Ropero, Televisor y Alfombra (hay flechas de página porque son 12) → «Velador» →
«Descargando Velador...» → aparece en el piso. La segunda vez sale de la caché, sin descargar.
También por texto o voz: «pon la tele», «coloca un armario».

## 7. Archivos

| Archivo | Qué hace |
|---|---|
| `CatalogoObjetos.cs` | Campos remotos en `EntradaObjeto` (`urlModelo`, `hashModelo`, `escalaModelo`, `rotacionYModelo`, `licencia`, `autor`), `urlManifiesto` y `Fusionar()` |
| `ManifiestoCatalogo.cs` | Formato de `catalogo.json` (`JsonUtility`) |
| `CatalogoRemoto.cs` | Manifiesto con copia sin conexión, descarga con límite de tamaño, SHA-256, caché, glTFast y red de seguridad (pivote, sombras, collider) |
| `ObjetosDinamicos.cs` | Copia del catálogo en memoria, fusión al iniciar, «Descargando...» y colocación al terminar |
| `PanelObjetos.cs` | Incluye los objetos remotos y se rearma cuando llega el manifiesto |
| `Editor/EscritorGLB.cs` | Escritor `.glb` mínimo (Unity → glTF) |
| `Editor/ExportadorCatalogoRemoto.cs` | Genera el catálogo remoto de ejemplo |
| `Editor/PruebasCatalogoRemoto.cs` | Pruebas automáticas |
| `Remoto~/catalogo.json`, `Remoto~/modelos/` | Catálogo remoto de ejemplo (Unity no importa carpetas terminadas en `~`) |
| `Remoto~/herramientas/nucleo.mjs` | Lógica de normalización (escala, giro, triángulos, pivote, manifiesto) |
| `Remoto~/herramientas/normalizar.mjs` | Normaliza un modelo |
| `Remoto~/herramientas/lote.mjs` + `modelos_kenney.csv` | Normaliza muchos desde una planilla |
| `GramaticaComandos.cs` | Gramática de voz (modo Comandos) armada desde el catálogo: objetos, categorías y verbos |

## 8. Qué tener en cuenta

- **Licencias:** solo CC0 o CC-BY con el autor registrado. Nada «encontrado en internet» sin
  licencia. Si hay CC-BY, la app ya muestra el crédito al colocar.
- **Rendimiento en Quest:** unos 1 500 triángulos por objeto (máximo ~5 000), texturas de
  512–1 024 px, una sub-malla por material y sin sombras proyectadas (la carga ya las apaga).
- **Seguridad:** usar solo `https`. Se rechaza cualquier archivo de más de 20 MB o cuyo SHA-256
  no coincida. No hay tokens en el APK: el hosting es de solo lectura.
- **Normalización:** la carga corrige el pivote y crea el collider, pero **no** puede adivinar
  la escala ni hacia dónde mira el frente. Eso lo resuelve `normalizar.mjs` antes de publicar.
- **IA (texto a 3D):** sirve para crear objetos que falten, siempre pasando por
  `normalizar.mjs` y revisión humana. Nunca en vivo desde las gafas (tarda minutos, cuesta por
  uso, calidad irregular).

## 9. Siguientes pasos

- [ ] Caja translúcida en el lugar mientras se descarga (hoy solo aparece «Descargando...»).
- [ ] Descargar en segundo plano los modelos remotos al iniciar, para que el primer clic sea
      inmediato.
- [ ] Miniaturas en los botones (`miniatura` en el manifiesto).
- [ ] Compresión KTX2 / meshopt: requiere agregar a Unity `com.unity.cloud.ktx` y
      `com.unity.meshopt.decompress`. Pedirlo al coordinador general, porque toca `Packages/`.
- [ ] Límite de tamaño de la caché y botón «borrar caché».
- [ ] Descargar el Furniture Kit de Kenney, correr `lote.mjs modelos_kenney.csv` y revisar
      orientación y tamaño de cada objeto en Unity.
- [ ] Reemplazar los modelos de ejemplo (primitivas) por los de Kenney.
- [ ] Solo si hace falta: servidor con búsqueda, subida de modelos o IA, que guarde los tokens
      del lado del servidor.
