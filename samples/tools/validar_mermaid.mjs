// Valida os diagramas Mermaid do README com mermaid.parse (mermaid 12.4 + jsdom).
// Uso: npm install mermaid@12.4.0 jsdom && node samples/tools/validar_mermaid.mjs README.md
import { readFileSync } from 'node:fs';
import { JSDOM } from 'jsdom';
const dom = new JSDOM('<!DOCTYPE html><body></body>', { pretendToBeVisual: true });
globalThis.window = dom.window; globalThis.document = dom.window.document;
for (const k of ['DOMParser','Element','HTMLElement','SVGElement','Node']) globalThis[k] = dom.window[k];
const { default: mermaid } = await import('mermaid');
mermaid.initialize({ startOnLoad: false });
const md = readFileSync(process.argv[2], 'utf8');
const blocos = [...md.matchAll(/^```mermaid\n([\s\S]*?)^```/gm)].map(m => m[1]);
let erros = 0;
for (const [i, b] of blocos.entries()) {
  try { const r = await mermaid.parse(b); console.log(`${i + 1}: ok ${r.diagramType}`); }
  catch (e) { erros++; console.log(`${i + 1}: ERRO ${String(e.message ?? e).split('\n').slice(0, 4).join(' | ')}`); }
}
console.log(`${blocos.length} diagramas, ${erros} erros`);
process.exit(erros ? 1 : 0);
