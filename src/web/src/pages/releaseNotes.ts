import type { Language } from '../i18n/format';

/** The files of docs/releases become part of the build, so the page and the repository cannot differ (REQ-011-AC2). */
const FILES: Record<string, string> = import.meta.glob('../../../../docs/releases/*.*.md', { query: '?raw', import: 'default', eager: true });

export type Block = { kind: 'title' | 'heading' | 'text'; text: string } | { kind: 'list'; items: string[] };

/** Reads the small part of Markdown that factory/scripts/release.py allows. */
export function parseNotes(markdown: string): Block[] {
  const blocks: Block[] = [];
  for (const line of markdown.split('\n').filter((l) => l.trim() !== '')) {
    const last = blocks.at(-1);
    if (line.startsWith('- ')) {
      if (last?.kind === 'list') last.items.push(line.slice(2));
      else blocks.push({ kind: 'list', items: [line.slice(2)] });
    } else if (line.startsWith('# ')) blocks.push({ kind: 'title', text: line.slice(2) });
    else if (line.startsWith('## ')) blocks.push({ kind: 'heading', text: line.slice(3) });
    else blocks.push({ kind: 'text', text: line });
  }
  return blocks;
}

/** 0.10.0 is newer than 0.9.0, so versions are compared number by number. */
export const newestFirst = (a: string, b: string) => b.localeCompare(a, 'en', { numeric: true });

export function releaseNotes(language: Language, files = FILES): { version: string; blocks: Block[] }[] {
  return Object.entries(files)
    .flatMap(([path, text]) => {
      const match = /\/(\d+\.\d+\.\d+)\.([a-z]+)\.md$/.exec(path);
      return match?.[1] && match[2] === language ? [{ version: match[1], blocks: parseNotes(text) }] : [];
    })
    .sort((a, b) => newestFirst(a.version, b.version));
}
