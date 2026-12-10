#!/usr/bin/env node
// GRUPO 2 – Catálogo híbrido: normaliza MUCHOS modelos desde una planilla CSV
// ------------------------------------------------------------------------------------------------
// Uso:
//   node lote.mjs modelos_kenney.csv --carpeta "C:/Descargas/kenney_furniture-kit/Models/GLTF format" \
//        [--licencia CC0 --autor Kenney --fuente "Kenney Furniture Kit"] [--solo id1,id2] [--max-tris 1500]
//
// Columnas del CSV (la primera fila no comentada es el encabezado; "#" al inicio = comentario):
//   archivo, id, etiqueta, categoria, altura, largo, rotar, sinonimos, licencia, autor, fuente
//   - sinonimos: separados por "|" (pueden tener hasta 3 palabras: "mesa de noche").
//   - licencia/autor/fuente vacíos → se usan los de la línea de comandos.
//   - altura: alto REAL en metros (la herramienta escala el modelo a esa altura).
//   - largo: en lugar de altura, el lado horizontal mayor en metros (alfombras y objetos planos).
//   - rotar: grados en Y si el frente del modelo no mira a +Z (prueben 180, 90 o -90).
// Las filas cuyo archivo no existe se saltan (con aviso); al final se muestra un resumen.
// ------------------------------------------------------------------------------------------------
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { normalizarId, normalizarModelo, registrarEnManifiesto } from './nucleo.mjs';

const aqui = path.dirname(fileURLToPath(import.meta.url));

function leerArgumentos(argv) {
  const a = { _: [] };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i].startsWith('--')) a[argv[i].slice(2)] = argv[i + 1] && !argv[i + 1].startsWith('--') ? argv[++i] : true;
    else a._.push(argv[i]);
  }
  return a;
}

/** Separa una línea CSV respetando comillas dobles ("a, b" es un solo campo). */
function partirLinea(linea) {
  const campos = [];
  let actual = '', comillas = false;
  for (let i = 0; i < linea.length; i++) {
    const ch = linea[i];
    if (ch === '"') {
      if (comillas && linea[i + 1] === '"') { actual += '"'; i++; } else comillas = !comillas;
    } else if (ch === ',' && !comillas) { campos.push(actual.trim()); actual = ''; }
    else actual += ch;
  }
  campos.push(actual.trim());
  return campos;
}

const args = leerArgumentos(process.argv.slice(2));
const rutaCsv = args._[0];
if (!rutaCsv || !args.carpeta) {
  console.error('Uso: node lote.mjs <modelos.csv> --carpeta <carpeta con los .glb> [--licencia CC0 --autor X --fuente Y] [--solo id1,id2]');
  process.exit(1);
}
const rutaManifiesto = path.resolve(args.manifiesto ?? path.join(aqui, '..', 'catalogo.json'));
const carpetaSalida = path.resolve(args['salida-dir'] ?? path.join(aqui, '..', 'modelos'));
const solo = args.solo ? String(args.solo).split(',').map(normalizarId) : null;

const lineas = fs.readFileSync(rutaCsv, 'utf8').replace(/^\uFEFF/, '').split(/\r?\n/)
  .filter(l => l.trim() && !l.trim().startsWith('#'));
const encabezado = partirLinea(lineas.shift()).map(c => c.toLowerCase());
const filas = lineas.map(l => Object.fromEntries(partirLinea(l).map((v, i) => [encabezado[i], v])));

const resumen = { ok: [], faltan: [], errores: [] };
for (const f of filas) {
  const id = normalizarId(f.id || path.parse(f.archivo || '').name);
  if (solo && !solo.includes(id)) continue;
  const entrada = path.resolve(args.carpeta, f.archivo || '');
  if (!f.archivo || !fs.existsSync(entrada)) { resumen.faltan.push(`${id} (${f.archivo})`); continue; }

  const salida = path.join(carpetaSalida, id + '.glb');
  try {
    const r = await normalizarModelo({
      entrada, salida, id, altura: f.altura || undefined, largo: f.largo || undefined, rotar: f.rotar || 0,
      maxTris: args['max-tris'], ladoTextura: args.textura,
    });
    const avisos = registrarEnManifiesto(rutaManifiesto, salida, {
      id, etiqueta: f.etiqueta, categoria: f.categoria ? normalizarId(f.categoria) : '',
      sinonimos: (f.sinonimos || '').split('|').map(s => s.trim()).filter(Boolean),
      licencia: f.licencia || args.licencia, autor: f.autor || args.autor, fuente: f.fuente || args.fuente || f.archivo,
    }, r);
    console.log(`OK ${id.padEnd(16)} ${String(r.tam.join(' × ')).padEnd(22)} m · ${r.trisAntes} → ${r.tris} tris · ` +
                `${(r.bytes.length / 1024).toFixed(1)} KB`);
    for (const a of avisos) console.warn(`   aviso: ${a}`);
    resumen.ok.push(id);
  } catch (e) {
    resumen.errores.push(`${id}: ${e.message}`);
    console.error(`ERROR ${id}: ${e.message}`);
  }
}

console.log(`\nResumen: ${resumen.ok.length} normalizados · ${resumen.faltan.length} sin archivo · ${resumen.errores.length} con error`);
if (resumen.faltan.length) console.log('Sin archivo (revisen el nombre en el CSV): ' + resumen.faltan.join(', '));
if (resumen.errores.length) { console.log('Errores:\n  ' + resumen.errores.join('\n  ')); process.exitCode = 1; }
if (resumen.ok.length) console.log('Siguiente paso: revisar en Unity (Visor → Grupo 2 → Probar catálogo remoto) y hacer commit de Remoto~/.');
