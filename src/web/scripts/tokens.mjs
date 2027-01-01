// Writes the colours of brand/tokens.json as CSS variables, so that no colour is typed twice.
import { readFileSync, writeFileSync } from 'node:fs';

const { color, semantic } = JSON.parse(readFileSync(new URL('../../../brand/tokens.json', import.meta.url), 'utf8'));
const kebab = (name) => name.replaceAll('.', '-').replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);
const lines = Object.entries(semantic).map(([name, reference]) => {
  const [group, shade] = reference.split('.');
  return `  --${kebab(name)}: ${color[group][shade]};`;
});
lines.push(`  --motif: ${color.violet[300]};`);
writeFileSync(
  new URL('../src/styles/_tokens.scss', import.meta.url),
  `// Generated from brand/tokens.json. Do not edit.\n:root {\n${lines.join('\n')}\n}\n`,
);
