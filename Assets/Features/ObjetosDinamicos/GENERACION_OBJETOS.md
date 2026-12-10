# Generación de objetos (Grupo 2)

Módulo que permite colocar muebles y objetos dentro de la casa cargada en el visor, con botones,
texto o voz. Estado al 09/12/2026.

## 1. Qué hace

- Coloca objetos 3D sobre el piso, donde apunta el usuario (o donde mira, sin gafas).
- Permite girar el último (90°), borrar el último o borrar todos.
- Organiza los objetos en pestañas por categoría (sala, cocina, baño, etc.).
- Amplía el catálogo sin tocar el código C#, con modelos que se descargan cuando se piden.

> Los objetos no se modelan ni se generan con IA en la app: se eligen de un catálogo preparado antes.

## 2. Arquitectura

```
Panel / texto / voz
        │
        ▼
ObjetosDinamicos.EjecutarTexto()
        │
        ▼
InterpreteComandos  ──►  acción + objeto
        │
        ▼
CatalogoObjetos  (locales + remotos)
        │  si es remoto y no está cargado
        ▼
CatalogoRemoto   (descarga, verifica, guarda, carga)
        │
        ▼
ColocadorObjetos (piso, orientación, choques)
```

| Archivo | Responsabilidad |
|---|---|
| `ObjetosDinamicos.cs` | Punto de entrada y coordinación |
| `InterpreteComandos.cs` | Convierte una frase en un comando |
| `GramaticaComandos.cs`, `VozEditor.cs` | Voz en Windows |
| `PanelObjetos.cs`, `ConsolaTexto.cs` | Panel en 3D y consola de texto |
| `CatalogoObjetos.cs`, `ManifiestoCatalogo.cs` | Datos del catálogo y formato del JSON |
| `CatalogoRemoto.cs` | Descarga y caché de modelos |
| `ColocadorObjetos.cs` | Colocar, girar y borrar |

## 3. Funcionamiento

### Intérprete

Pasa el texto a minúsculas sin tildes, descarta palabras de relleno, identifica el verbo (poner,
borrar, girar, mostrar) y busca el objeto por nombre o sinónimo. Es una gramática local, sin IA.
"silla" sola equivale a "pon una silla".

### Colocación

1. Lanza un rayo y toma el primer punto del edificio que sea piso (normal vertical > 0,7).
2. Si no encuentra piso, usa un punto 2 m frente a la cámara.
3. Apoya el objeto por la base y lo gira hacia el usuario.
4. Si choca con una pared u otro objeto, lo acerca en pasos de 0,25 m (máximo 2 m). Si no hay
   espacio, no lo coloca y avisa.

### Catálogo híbrido

| Tipo | Dónde está | Cuándo se carga |
|---|---|---|
| Local | Dentro de la app (prefabs) | Siempre disponible |
| Remoto | `Remoto~/catalogo.json` + archivos `.glb` | La lista al iniciar; cada modelo la primera vez que se pide |

Cada modelo descargado se verifica con SHA-256, se guarda en el dispositivo y se carga con glTFast.
Sin conexión se usan la última lista y los modelos ya guardados. Límite: 20 MB por archivo.

## 4. Cómo se agregan objetos

Las herramientas están en `Remoto~/herramientas/` (Node 18 o superior, `npm install` una vez).

| Script | Uso |
|---|---|
| `normalizar.mjs` | Prepara un `.glb` que ya se tiene |
| `lote.mjs` | Prepara muchos desde una planilla (hay una para el kit de Kenney) |
| `buscar.mjs` | Busca en Poly Pizza, descarga y prepara desde `lista_objetos.csv` |

La preparación escala el modelo a su medida real, puede girarlo, reduce triángulos si pasa de
1500, deja el pivote en la base y lo registra en `catalogo.json`.

```powershell
cd "Assets/Features/ObjetosDinamicos/Remoto~/herramientas"
$env:POLYPIZZA_KEY = "tu_clave"                      # gratis en https://poly.pizza/settings/api
node buscar.mjs lista_objetos.csv --previsualizar    # ver candidatos
node buscar.mjs lista_objetos.csv                    # descargar y agregar
```

La clave es personal y no se guarda en el repositorio. El primer resultado de una búsqueda puede
no corresponder (para "piano" salió un microchip), así que conviene previsualizar y escribir el ID
elegido en la columna `modelo`.

## 5. Qué se colocó en el catálogo

**Locales (8):** silla, mesa, sofá, cama, planta, lámpara, banca y estante.

**Remotos provisionales (12), hechos con figuras simples en Unity:** velador, ropero, cómoda,
televisor, alfombra, escritorio, refrigeradora, estufa, taburete, inodoro, lavatorio y espejo.

**Remotos desde Poly Pizza (25):**

| Objeto | Modelo | Autor | Licencia | Triángulos |
|---|---|---|---|---|
| Piano | [ver](https://poly.pizza/m/7U-93vxPOER) | jeremy | CC-BY 3.0 | 1822 |
| Acuario | [ver](https://poly.pizza/m/FLnlsLbY2s) | J-Toastie | CC-BY 3.0 | 746 |
| Guitarra | [ver](https://poly.pizza/m/5Fp8gpomrb) | Quaternius | CC0 | 1500 |
| Microondas | [ver](https://poly.pizza/m/vUsvf2HGDv) | Kenney | CC0 | 256 |
| Bicicleta | [ver](https://poly.pizza/m/19VoUuA2pcN) | Poly by Google | CC-BY 3.0 | 1709 |
| Ventilador | [ver](https://poly.pizza/m/QrJbW8duc6) | Neko | CC-BY 3.0 | 1855 |
| Laptop | [ver](https://poly.pizza/m/GnbwSUiVty) | Kenney | CC0 | 136 |
| Libros | [ver](https://poly.pizza/m/dxt7dETAy9) | CreativeTrio | CC0 | 360 |
| Reloj de pie | [ver](https://poly.pizza/m/09YKIkFZnA) | CreativeTrio | CC0 | 547 |
| Chimenea | [ver](https://poly.pizza/m/nzxZYIOCIr) | Quaternius | CC0 | 360 |
| Lavadora | [ver](https://poly.pizza/m/C7HZypH3D6) | Kenney | CC0 | 892 |
| Tina | [ver](https://poly.pizza/m/2MbbdwbTjt) | CreativeTrio | CC0 | 474 |
| Ducha | [ver](https://poly.pizza/m/eleYtAGZuA) | Kenney | CC0 | 1232 |
| Basurero | [ver](https://poly.pizza/m/i7HDuYDLkx) | Quaternius | CC0 | 260 |
| Árbol | [ver](https://poly.pizza/m/MSuchZNT2G) | ParfaitUwU | CC-BY 3.0 | 420 |
| Carro | [ver](https://poly.pizza/m/75h3mi6uHuC) | Poly by Google | CC-BY 3.0 | 1500 |
| Perro | [ver](https://poly.pizza/m/y4wdQpg767) | Quaternius | CC0 | 1936 |
| Gato | [ver](https://poly.pizza/m/6dM1J6f6pm9) | Poly by Google | CC-BY 3.0 | 594 |
| Parrilla | [ver](https://poly.pizza/m/ZZyQvAYY5L) | CreativeTrio | CC0 | 655 |
| Sombrilla | [ver](https://poly.pizza/m/2Wm3kiZWh_R) | Poly by Google | CC-BY 3.0 | 196 |
| Batería | [ver](https://poly.pizza/m/4l5jRtpTec) | J-Toastie | CC-BY 3.0 | 5302 |
| Jarrón | [ver](https://poly.pizza/m/52xZtzRG244) | Jarlan Perez | CC-BY 3.0 | 420 |
| Extintor | [ver](https://poly.pizza/m/LtrzDvRya9) | dook | CC-BY 3.0 | 692 |
| Radio | [ver](https://poly.pizza/m/ShNRjTDU3i) | Kenney | CC0 | 864 |
| Caja | [ver](https://poly.pizza/m/HvjissDrdr) | Kenney | CC0 | 124 |

Total: 45 objetos. Los modelos CC-BY exigen dar crédito; la app muestra el autor al colocarlos.

## 6. Estado y pendientes

**Por verificar**

- Revisar en Unity el tamaño y la orientación de los 25 modelos de Poly Pizza.
- Probar la descarga en las gafas.

**Por hacer antes de usarlo en las gafas**

- `urlManifiesto` apunta hoy a una ruta local del proyecto. Hay que cambiarlo a la dirección
  publicada en GitHub (ver `CATALOGO_HIBRIDO.md`, sección 5) y subir la carpeta `Remoto~`.

**Limitaciones**

- Un objeto por pedido: "dos sillas" coloca una.
- Borrar y girar afectan solo al último colocado.
- No se pueden mover objetos ni guardar la distribución.
- Solo se colocan sobre el piso (no en paredes ni techo).
- La voz funciona en Windows; en las gafas se usan los botones.

Más detalle: `CATALOGO_HIBRIDO.md` y `MEJORAS_PENDIENTES.md`.
