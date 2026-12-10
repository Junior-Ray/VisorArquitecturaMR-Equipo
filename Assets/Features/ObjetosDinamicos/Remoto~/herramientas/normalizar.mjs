#!/usr/bin/env node
// GRUPO 2 – Catálogo híbrido: normaliza UN modelo externo y lo registra en catalogo.json
// ------------------------------------------------------------------------------------------------
// Instalar una vez (en esta carpeta):   npm install
// Uso:
//   node normalizar.mjs <modelo.glb|.gltf> --id lampara_mesa --altura 0.5 --categoria iluminacion \
//        --etiqueta "Lámpara de mesa" --sinonimos "lámpara de mesa,lamparita,lamparitas" \
//        --licencia CC0 --autor "Kenney" --fuente "Kenney Furniture Kit"
// Para muchos modelos a la vez: lote.mjs con una planilla CSV (ver modelos_kenney.csv).
//
// Qué hace (lo que el colocador y la Quest necesitan):
//   1. Escala a metros: --altura (alto real en m), --largo (lado horizontal mayor en m, para objetos
//      planos como alfombras) o --escala (factor directo).
//   2. Gira en Y con --rotar (grados) para que el FRENTE mire a +Z.
//   3. Si pasa de --max-tris (1500 por defecto) simplifica con meshoptimizer.
//   4. Texturas a --textura px (1024 por defecto) si está instalado "sharp" (opcional).
//   5. Pivote en la base, centrado en X/Z, al final para que nada lo mueva.
//   6. Escribe ../modelos/<id>.glb y agrega o actualiza la entrada en ../catalogo.json.
// Sinónimos: separados por coma; pueden tener hasta 3 palabras ("mesa de noche").
// Opciones extra: --salida <archivo.glb>  --manifiesto <catalogo.json>
// Fuentes recomendadas (CC0): Kenney (kenney.nl), Quaternius (quaternius.com), Poly Pizza filtrando CC0.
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

const args = leerArgumentos(process.argv.slice(2));
const entrada = args._[0];
if (!entrada || !args.id) {
  console.error('Uso: node normalizar.mjs <modelo.glb> --id <id> [--altura m | --escala f] [--rotar grados] ' +
                '[--categoria id] [--etiqueta texto] [--sinonimos a,b] [--licencia CC0] [--autor nombre] [--fuente texto]');
  process.exit(1);
}
if (!fs.existsSync(entrada)) { console.error('ERROR: no existe ' + entrada); process.exit(1); }

const id = normalizarId(args.id);
const salida = path.resolve(args.salida ?? path.join(aqui, '..', 'modelos', id + '.glb'));
const rutaManifiesto = path.resolve(args.manifiesto ?? path.join(aqui, '..', 'catalogo.json'));

try {
  const r = await normalizarModelo({
    entrada, salida, id, altura: args.altura, largo: args.largo, escala: args.escala, rotar: args.rotar,
    maxTris: args['max-tris'], ladoTextura: args.textura,
  });
  const avisos = registrarEnManifiesto(rutaManifiesto, salida, {
    id, etiqueta: args.etiqueta, categoria: args.categoria ? normalizarId(args.categoria) : '',
    sinonimos: args.sinonimos ? String(args.sinonimos).split(',').map(s => s.trim()).filter(Boolean) : [],
    licencia: args.licencia, autor: args.autor, fuente: args.fuente ?? path.basename(entrada),
  }, r);
  console.log(`OK ${id}: ${r.tam[0]} × ${r.tam[1]} × ${r.tam[2]} m · ${r.trisAntes} → ${r.tris} triángulos · ` +
              `${(r.bytes.length / 1024).toFixed(1)} KB → ${path.relative(process.cwd(), salida)}`);
  for (const a of avisos) console.warn('Aviso: ' + a);
} catch (e) {
  console.error('ERROR: ' + e.message);
  process.exit(1);
}
