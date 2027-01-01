import { parseNotes, releaseNotes } from './releaseNotes';

const files = {
  '/docs/releases/0.9.0.en.md': '# Version 0.9.0',
  '/docs/releases/0.10.0.en.md': '# Version 0.10.0',
  '/docs/releases/0.10.0.de.md': '# Version 0.10.0',
};

test('REQ-011-AC1 the newest version comes first, in the chosen language', () => {
  expect(releaseNotes('en', files).map((r) => r.version)).toEqual(['0.10.0', '0.9.0']);
  expect(releaseNotes('de', files).map((r) => r.version)).toEqual(['0.10.0']);
});

test('REQ-011-AC2 the notes of the repository are part of the build', () => {
  expect(releaseNotes('en').length).toBeGreaterThan(0);
  expect(releaseNotes('de')).toHaveLength(releaseNotes('en').length);
});

test('headings, text and lists are read', () => {
  expect(parseNotes('# T\n\nText\n\n## H\n\n- a\n- b\n')).toEqual([
    { kind: 'title', text: 'T' },
    { kind: 'text', text: 'Text' },
    { kind: 'heading', text: 'H' },
    { kind: 'list', items: ['a', 'b'] },
  ]);
});
