// GRUPO 2 – Catálogo híbrido: núcleo de normalización (lo usan normalizar.mjs y lote.mjs)
// ------------------------------------------------------------------------------------------------
// normalizarModelo: escala a metros (por alto real, por largo horizontal mayor o por factor), gira para que el frente mire a +Z, simplifica si hay demasiados
// triángulos, reduce texturas (si está "sharp"), limpia y deja el pivote en la base, centrado.
// registrarEnManifiesto: agrega o reemplaza la entrada del objeto en catalogo.json.
// ------------------------------------------------------------------------------------------------
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { center, dedup, getBounds, prune, simplify, weld, textureCompress } from '@gltf-transform/functions';
import { MeshoptSimplifier } from 'meshoptimizer';

/** Minúsculas, sin tildes y con "_" en lugar de espacios, igual que los id del catálogo en Unity. */
export function normalizarId(s) {
  return String(s).normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().trim().replace(/\s+/g, '_');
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

let io = null;
async function obtenerIO() {
  if (io) return io;
  await MeshoptSimplifier.ready;
  io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
  return io;
}

/**
 * @param {object} o  entrada, salida, id, altura? | largo? | escala?, rotar?, maxTris=1500, ladoTextura=1024
 * @returns {{bytes: Uint8Array, tris: number, trisAntes: number, tam: number[]}}
 */
export async function normalizarModelo(o) {
  const lector = await obtenerIO();
  const doc = await lector.read(o.entrada);
  const escena = doc.getRoot().getDefaultScene() ?? doc.getRoot().listScenes()[0];
  if (!escena) throw new Error('El modelo no tiene escena.');

  // 1–2. Escala y giro: se envuelve todo en un nodo raíz nuevo.
  const antes = getBounds(escena);
  const altoOriginal = antes.max[1] - antes.min[1];
  let factor = 1;
  if (o.altura) {
    if (!(altoOriginal > 0)) throw new Error('No se pudo medir el alto del modelo.');
    factor = Number(o.altura) / altoOriginal;
  } else if (o.largo) {
    // Objetos planos (alfombras): el alto no sirve de referencia; se usa el lado horizontal mayor.
    const largoOriginal = Math.max(antes.max[0] - antes.min[0], antes.max[2] - antes.min[2]);
    if (!(largoOriginal > 0)) throw new Error('No se pudo medir el largo del modelo.');
    factor = Number(o.largo) / largoOriginal;
  } else if (o.escala) {
    factor = Number(o.escala);
  }
  const rad = (Number(o.rotar ?? 0) * Math.PI) / 180;
  const raiz = doc.createNode(o.id)
    .setScale([factor, factor, factor])
    .setRotation([0, Math.sin(rad / 2), 0, Math.cos(rad / 2)]);
  for (const hijo of escena.listChildren()) {
    escena.removeChild(hijo);
    raiz.addChild(hijo);
  }
  escena.addChild(raiz);

  // 3. Simplificar si hace falta.
  const maxTris = Number(o.maxTris ?? 1500);
  const trisAntes = contarTriangulos(doc);
  if (trisAntes > maxTris) {
    const ratio = Math.max(0.01, maxTris / trisAntes);
    await doc.transform(weld(), simplify({ simplifier: MeshoptSimplifier, ratio, error: 0.01 }));
  }

  // 4. Texturas (opcional: requiere "sharp").
  if (doc.getRoot().listTextures().length > 0) {
    try {
      const sharp = (await import('sharp')).default;
      const lado = Number(o.ladoTextura ?? 1024);
      await doc.transform(textureCompress({ encoder: sharp, resize: [lado, lado] }));
    } catch {
      console.warn('  Aviso: "sharp" no está instalado; las texturas no se redujeron (npm install sharp).');
    }
  }

  // 5. Limpiar y dejar el pivote en la base, centrado en X/Z (al final, para que nada lo mueva).
  await doc.transform(dedup(), prune(), center({ pivot: 'below' }));
  const tris = contarTriangulos(doc);
  const bytes = await lector.writeBinary(doc);
  fs.mkdirSync(path.dirname(o.salida), { recursive: true });
  fs.writeFileSync(o.salida, bytes);

  const despues = getBounds(doc.getRoot().getDefaultScene() ?? doc.getRoot().listScenes()[0]);
  const tam = [0, 1, 2].map(i => +(despues.max[i] - despues.min[i]).toFixed(3));
  return { bytes, tris, trisAntes, tam };
}

/** Agrega o reemplaza la entrada del objeto en catalogo.json. Devuelve la lista de avisos. */
export function registrarEnManifiesto(rutaManifiesto, salida, datos, resultado) {
  const manifiesto = fs.existsSync(rutaManifiesto)
    ? JSON.parse(fs.readFileSync(rutaManifiesto, 'utf8'))
    : { version: 1, categorias: [], objetos: [] };
  manifiesto.objetos ??= [];
  const registro = {
    id: datos.id,
    etiqueta: datos.etiqueta || datos.id.charAt(0).toUpperCase() + datos.id.slice(1).replace(/_/g, ' '),
    categoria: datos.categoria ?? '',
    sinonimos: datos.sinonimos ?? [],
    url: path.relative(path.dirname(rutaManifiesto), salida).split(path.sep).join('/'),
    sha256: createHash('sha256').update(resultado.bytes).digest('hex'),
    bytes: resultado.bytes.length,
    triangulos: resultado.tris,
    escala: 1.0,
    rotacionY: 0.0,
    licencia: datos.licencia ?? '',
    autor: datos.autor ?? '',
    fuente: datos.fuente ?? '',
  };
  const i = manifiesto.objetos.findIndex(o => o && o.id === datos.id);
  if (i >= 0) manifiesto.objetos[i] = registro; else manifiesto.objetos.push(registro);
  fs.writeFileSync(rutaManifiesto, JSON.stringify(manifiesto, null, 4) + '\n');

  const avisos = [];
  const largos = registro.sinonimos.filter(s => s.trim().split(/\s+/).length > 3);
  if (largos.length) avisos.push('el intérprete reconoce nombres de hasta 3 palabras; no coincidirán: ' + largos.join(', '));
  if (!registro.licencia) avisos.push('falta la licencia. No publiques modelos sin licencia clara (ideal CC0).');
  if (!registro.categoria) avisos.push('sin categoría: aparecerá en la pestaña «Otros».');
  if (resultado.tris > 5000) avisos.push('más de 5000 triángulos; en Quest conviene bajar --max-tris.');
  return avisos;
}
