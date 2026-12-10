#!/usr/bin/env node
// GRUPO 2 – Catálogo híbrido: busca modelos en Poly Pizza, los normaliza y los agrega a catalogo.json
// ------------------------------------------------------------------------------------------------
// Clave: crear cuenta gratis en https://poly.pizza → https://poly.pizza/settings/api y guardarla en la
// variable de entorno POLYPIZZA_KEY (nunca en el repositorio).
//     PowerShell:  $env:POLYPIZZA_KEY = "tu_clave"
// Uso:
//   node buscar.mjs lista_objetos.csv --previsualizar     muestra candidatos; no descarga ni escribe
//   node buscar.mjs lista_objetos.csv                     descarga y agrega los que faltan
//   Opciones: --solo id1,id2  --reemplazar  --permitir-ccby  --max-tris 1500
//
// Columnas del CSV: id, etiqueta, categoria, busqueda, altura, largo, rotar, sinonimos, modelo
//   - busqueda: en INGLÉS (la biblioteca está etiquetada en inglés).
//   - altura / largo: medida REAL en metros (una de las dos es obligatoria).
//   - sinonimos: separados por "|".
//   - modelo: opcional, ID de Poly Pizza elegido tras previsualizar. Vacío = el primer candidato.
// Por defecto solo se aceptan modelos CC0; con --permitir-ccby también CC-BY (la app muestra el crédito).
// El primer resultado puede no ser el adecuado: SIEMPRE revisar en Unity antes de hacer push.
// ------------------------------------------------------------------------------------------------
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { normalizarId, normalizarModelo, registrarEnManifiesto } from './nucleo.mjs';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const API = process.env.POLYPIZZA_API ?? 'https://api.poly.pizza/v1'; // La variable solo es para pruebas.
const MAXIMO_BYTES = 20 * 1024 * 1024; // Mismo límite que CatalogoRemoto.cs.

function leerArgumentos(argv) {
  const a = { _: [] };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i].startsWith('--')) a[argv[i].slice(2)] = argv[i + 1] && !argv[i + 1].startsWith('--') ? argv[++i] : true;
    else a._.push(argv[i]);
  }
  return a;
}

/** Separa una línea CSV respetando comillas dobles. */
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

const dormir = ms => new Promise(r => setTimeout(r, ms));

async function pedir(ruta, clave) {
  for (let intento = 1; ; intento++) {
    const r = await fetch(API + ruta, { headers: { 'X-Auth-Token': clave }, signal: AbortSignal.timeout(30000) });
    if (r.ok) return r.json();
    if (r.status === 401) throw new Error('Poly Pizza rechazó la clave (HTTP 401). Revisa POLYPIZZA_KEY.');
    if (r.status === 429 && intento < 4) { await dormir(2000 * intento); continue; }
    throw new Error(`Poly Pizza respondió HTTP ${r.status} en ${ruta}`);
  }
}

/** Lee un resultado de la API tolerando variaciones en los nombres de los campos. */
function leerModelo(m) {
  return {
    id: m.ID ?? m.id,
    titulo: m.Title ?? m.title ?? '',
    autor: m.Creator?.Username ?? m.creator?.username ?? '',
    licencia: String(m.Licence ?? m.License ?? m.license ?? ''),
    descarga: m.Download ?? m.download ?? '',
    tris: m.TriangleCount ?? m['Tri Count'] ?? m.triangleCount ?? '?',
    vista: m.Thumbnail ?? m.thumbnail ?? '',
  };
}

function licenciaAceptada(licencia, ccby) {
  const l = licencia.toUpperCase().replace(/[\s_]+/g, '-');
  if (l.startsWith('CC0')) return true;
  return ccby && /^CC-BY(-\d|$)/.test(l); // Excluye NC, ND y SA.
}

async function descargar(url, destino) {
  const local = process.env.POLYPIZZA_API ? 'http://127.0.0.1' : 'https://';
  if (!url.startsWith('https://') && !url.startsWith(local)) throw new Error('Enlace de descarga no válido: ' + url);
  const r = await fetch(url, { signal: AbortSignal.timeout(60000) });
  if (!r.ok) throw new Error(`No se pudo descargar (HTTP ${r.status}).`);
  if (Number(r.headers.get('content-length') ?? 0) > MAXIMO_BYTES) throw new Error('El modelo pasa de 20 MB.');
  const datos = Buffer.from(await r.arrayBuffer());
  if (datos.length > MAXIMO_BYTES) throw new Error('El modelo pasa de 20 MB.');
  if (datos.subarray(0, 4).toString() !== 'glTF') throw new Error('Lo descargado no es un archivo .glb.');
  fs.writeFileSync(destino, datos);
}

const args = leerArgumentos(process.argv.slice(2));
// "--previsualizar lista.csv" también debe funcionar.
for (const bandera of ['previsualizar', 'reemplazar', 'permitir-ccby'])
  if (typeof args[bandera] === 'string') { args._.push(args[bandera]); args[bandera] = true; }
const rutaCsv = args._[0];
const clave = process.env.POLYPIZZA_KEY;
if (!rutaCsv || !fs.existsSync(rutaCsv)) {
  console.error('Uso: node buscar.mjs <lista.csv> [--previsualizar] [--solo id1,id2] [--reemplazar] [--permitir-ccby]');
  process.exit(1);
}
if (!clave) {
  console.error('Falta la variable de entorno POLYPIZZA_KEY (clave gratis en https://poly.pizza/settings/api).');
  process.exit(1);
}

const rutaManifiesto = path.resolve(args.manifiesto ?? path.join(aqui, '..', 'catalogo.json'));
const carpetaSalida = path.resolve(args['salida-dir'] ?? path.join(aqui, '..', 'modelos'));
const solo = args.solo ? String(args.solo).split(',').map(normalizarId) : null;
const existentes = new Set(fs.existsSync(rutaManifiesto)
  ? JSON.parse(fs.readFileSync(rutaManifiesto, 'utf8')).objetos.map(o => o.id) : []);

const lineas = fs.readFileSync(rutaCsv, 'utf8').replace(/^﻿/, '').split(/\r?\n/)
  .filter(l => l.trim() && !l.trim().startsWith('#'));
const encabezado = partirLinea(lineas.shift() ?? '').map(c => c.toLowerCase());
const filas = lineas.map(l => Object.fromEntries(partirLinea(l).map((v, i) => [encabezado[i], v])));

const temporal = fs.mkdtempSync(path.join(os.tmpdir(), 'g2-polypizza-'));
const resumen = { agregados: [], saltados: [], errores: [] };
try {
  for (const f of filas) {
    const id = normalizarId(f.id || '');
    if (!id || (solo && !solo.includes(id))) continue;
    if (existentes.has(id) && !args.reemplazar && !args.previsualizar) { resumen.saltados.push(id); continue; }
    try {
      if (!f.altura && !f.largo) throw new Error('falta la medida real (columna altura o largo).');
      let candidatos;
      if (f.modelo && !args.previsualizar) {
        candidatos = [leerModelo(await pedir('/model/' + encodeURIComponent(f.modelo), clave))];
      } else {
        const r = await pedir(`/search/${encodeURIComponent(f.busqueda || id)}?limit=30`, clave);
        candidatos = (r.results ?? []).map(leerModelo);
      }
      candidatos = candidatos.filter(m => m.descarga && licenciaAceptada(m.licencia, args['permitir-ccby']));
      if (!candidatos.length) throw new Error('sin modelos con licencia aceptada (prueba otra búsqueda o --permitir-ccby).');

      if (args.previsualizar) {
        console.log(`\n${id} («${f.busqueda || id}»)`);
        for (const m of candidatos.slice(0, 5))
          console.log(`  ${m.id}  ${m.titulo} · ${m.autor} · ${m.licencia} · ${m.tris} tris\n      ${m.vista}`);
        continue;
      }

      const m = candidatos[0];
      const entrada = path.join(temporal, id + '.glb');
      await descargar(m.descarga, entrada);
      const salida = path.join(carpetaSalida, id + '.glb');
      const r = await normalizarModelo({
        entrada, salida, id, altura: f.altura || undefined, largo: f.largo || undefined, rotar: f.rotar || 0,
        maxTris: args['max-tris'], ladoTextura: args.textura,
      });
      const avisos = registrarEnManifiesto(rutaManifiesto, salida, {
        id, etiqueta: f.etiqueta, categoria: f.categoria ? normalizarId(f.categoria) : '',
        sinonimos: (f.sinonimos || '').split('|').map(s => s.trim()).filter(Boolean),
        licencia: m.licencia.toUpperCase().startsWith('CC0') ? 'CC0' : m.licencia,
        autor: m.autor, fuente: `https://poly.pizza/m/${m.id}`,
      }, r);
      console.log(`OK ${id.padEnd(16)} «${m.titulo}» de ${m.autor} · ${r.tam.join(' × ')} m · ${r.tris} tris`);
      for (const a of avisos) console.warn('   aviso: ' + a);
      resumen.agregados.push(id);
    } catch (e) {
      resumen.errores.push(`${id}: ${e.message}`);
      console.error(`ERROR ${id}: ${e.message}`);
    }
  }
} finally {
  fs.rmSync(temporal, { recursive: true, force: true });
}

if (!args.previsualizar) {
  console.log(`\nResumen: ${resumen.agregados.length} agregados · ${resumen.saltados.length} ya existían · ${resumen.errores.length} con error`);
  if (resumen.agregados.length) console.log('Revisa tamaño y orientación en Unity antes de hacer commit de Remoto~/.');
}
if (resumen.errores.length) process.exitCode = 1;
