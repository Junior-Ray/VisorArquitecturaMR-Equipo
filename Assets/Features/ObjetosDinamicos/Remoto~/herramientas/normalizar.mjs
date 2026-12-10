#!/usr/bin/env node
// GRUPO 2 – Catálogo híbrido: normaliza un modelo externo y lo registra en catalogo.json
// ------------------------------------------------------------------------------------------------
// Instalar una vez (en esta carpeta):   npm install
// Uso:
//   node normalizar.mjs <modelo.glb|.gltf> --id lampara_mesa --altura 0.5 \
//        --etiqueta "Lámpara de mesa" --sinonimos "lamparita,lamparitas" \
//        --licencia CC0 --autor "Kenney" --fuente "Kenney Furniture Kit"
//
// Qué hace (lo que el colocador y la Quest necesitan):
//   1. Escala a metros: --altura (alto real en m) o --escala (factor directo).
//   2. Gira en Y con --rotar (grados) para que el FRENTE mire a +Z.
//   3. Si pasa de --max-tris (1500 por defecto) simplifica con meshoptimizer.
//   4. Texturas a --textura px (1024 por defecto) si está instalado "sharp" (opcional).
//   5. Pivote en la base, centrado en X/Z (pivot "below"), al final para que nada lo mueva.
//   6. Limpia (dedup + prune), escribe ../modelos/<id>.glb y agrega o actualiza la entrada
//      en ../catalogo.json con sha256, bytes, triángulos y licencia.
// Opciones extra: --salida <archivo.glb>  --manifiesto <catalogo.json>
// Fuentes recomendadas (CC0): Kenney (kenney.nl), Quaternius (quaternius.com), Poly Pizza filtrando CC0.
// ------------------------------------------------------------------------------------------------
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { center, dedup, getBounds, prune, simplify, weld, textureCompress } from '@gltf-transform/functions';
import { MeshoptSimplifier } from 'meshoptimizer';

const aqui = path.dirname(fileURLToPath(import.meta.url));

function leerArgumentos(argv) {
  const a = { _: [] };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i].startsWith('--')) a[argv[i].slice(2)] = argv[i + 1] && !argv[i + 1].startsWith('--') ? argv[++i] : true;
    else a._.push(argv[i]);
  }
  return a;
}

function salir(mensaje) {
  console.error('ERROR: ' + mensaje);
  process.exit(1);
}

/** Minúsculas y sin tildes, igual que CatalogoObjetos.Normalizar en Unity. */
function normalizarId(s) {
  return s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().trim().replace(/\s+/g, '_');
}

function contarTriangulos(doc) {
  let total = 0;
  for (const nodo of doc.getRoot().listNodes()) {
    const malla = nodo.getMesh();
    if (!malla) continue;
    for (const p of malla.listPrimitives()) {
      if (p.getMode() !== 4) continue; // Solo TRIANGLES.
      const indices = p.getIndices();
      total += (indices ? indices.getCount() : p.getAttribute('POSITION').getCount()) / 3;
    }
  }
  return Math.round(total);
}

const args = leerArgumentos(process.argv.slice(2));
const entrada = args._[0];
if (!entrada || !args.id) {
  salir('Uso: node normalizar.mjs <modelo.glb> --id <id> [--altura m | --escala f] [--rotar grados] ' +
        '[--etiqueta texto] [--sinonimos a,b] [--licencia CC0] [--autor nombre] [--fuente texto]');
}
if (!fs.existsSync(entrada)) salir('No existe ' + entrada);

const id = normalizarId(String(args.id));
const maxTris = Number(args['max-tris'] ?? 1500);
const ladoTextura = Number(args.textura ?? 1024);
const salida = path.resolve(args.salida ?? path.join(aqui, '..', 'modelos', id + '.glb'));
const rutaManifiesto = path.resolve(args.manifiesto ?? path.join(aqui, '..', 'catalogo.json'));

await MeshoptSimplifier.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(entrada);
const escena = doc.getRoot().getDefaultScene() ?? doc.getRoot().listScenes()[0];
if (!escena) salir('El modelo no tiene escena.');

// 1–2. Escala y giro: se envuelve todo en un nodo raíz nuevo.
const antes = getBounds(escena);
const altoOriginal = antes.max[1] - antes.min[1];
let factor = 1;
if (args.altura) {
  if (altoOriginal <= 0) salir('No se pudo medir el alto del modelo.');
  factor = Number(args.altura) / altoOriginal;
} else if (args.escala) {
  factor = Number(args.escala);
}
const grados = Number(args.rotar ?? 0);
const rad = (grados * Math.PI) / 180;
const raiz = doc.createNode(id)
  .setScale([factor, factor, factor])
  .setRotation([0, Math.sin(rad / 2), 0, Math.cos(rad / 2)]);
for (const hijo of escena.listChildren()) {
  escena.removeChild(hijo);
  raiz.addChild(hijo);
}
escena.addChild(raiz);

// 3. Simplificar si hace falta.
const trisAntes = contarTriangulos(doc);
if (trisAntes > maxTris) {
  const ratio = Math.max(0.01, maxTris / trisAntes);
  await doc.transform(weld(), simplify({ simplifier: MeshoptSimplifier, ratio, error: 0.01 }));
}

// 4. Texturas (opcional: requiere "sharp").
if (doc.getRoot().listTextures().length > 0) {
  try {
    const sharp = (await import('sharp')).default;
    await doc.transform(textureCompress({ encoder: sharp, resize: [ladoTextura, ladoTextura] }));
  } catch {
    console.warn('Aviso: "sharp" no está instalado; las texturas no se redujeron (npm install sharp).');
  }
}

// 5. Limpiar y dejar el pivote en la base, centrado en X/Z.
await doc.transform(dedup(), prune(), center({ pivot: 'below' }));
const tris = contarTriangulos(doc);
const bytes = await io.writeBinary(doc);
fs.mkdirSync(path.dirname(salida), { recursive: true });
fs.writeFileSync(salida, bytes);

const despues = getBounds(doc.getRoot().getDefaultScene() ?? doc.getRoot().listScenes()[0]);
const tam = [0, 1, 2].map(i => +(despues.max[i] - despues.min[i]).toFixed(3));

// Manifiesto: agrega o reemplaza la entrada con este id.
const manifiesto = fs.existsSync(rutaManifiesto)
  ? JSON.parse(fs.readFileSync(rutaManifiesto, 'utf8'))
  : { version: 1, objetos: [] };
manifiesto.objetos ??= [];
const url = path.relative(path.dirname(rutaManifiesto), salida).split(path.sep).join('/');
const registro = {
  id,
  etiqueta: args.etiqueta ?? id.charAt(0).toUpperCase() + id.slice(1),
  sinonimos: args.sinonimos ? String(args.sinonimos).split(',').map(s => s.trim()).filter(Boolean) : [],
  url,
  sha256: createHash('sha256').update(bytes).digest('hex'),
  bytes: bytes.length,
  triangulos: tris,
  escala: 1.0,
  rotacionY: 0.0,
  licencia: args.licencia ?? '',
  autor: args.autor ?? '',
  fuente: args.fuente ?? path.basename(entrada),
};
const i = manifiesto.objetos.findIndex(o => o && o.id === id);
if (i >= 0) manifiesto.objetos[i] = registro; else manifiesto.objetos.push(registro);
fs.writeFileSync(rutaManifiesto, JSON.stringify(manifiesto, null, 4) + '\n');

console.log(`OK ${id}: ${tam[0]} × ${tam[1]} × ${tam[2]} m · ${trisAntes} → ${tris} triángulos · ` +
            `${(bytes.length / 1024).toFixed(1)} KB → ${path.relative(process.cwd(), salida)}`);
const conEspacios = registro.sinonimos.filter(s => /\s/.test(s));
if (conEspacios.length) console.warn('Aviso: el intérprete busca palabra por palabra; estos sinónimos nunca coincidirán: ' + conEspacios.join(', '));
if (!registro.licencia) console.warn('Aviso: falta --licencia. No publiques modelos sin licencia clara (ideal CC0).');
if (tris > 5000) console.warn('Aviso: más de 5000 triángulos; en Quest conviene bajar --max-tris.');
