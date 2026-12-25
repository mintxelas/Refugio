import { readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';

const sharedSrc = path.resolve(__dirname, '../../Refugio.Web/ClientApp/src');
const sharedModules = [
  'types.ts', 'labels.ts', 'format.ts', 'dates.ts', 'dogForm.ts', 'taxLines.ts',
  ...readdirSync(path.join(sharedSrc, 'api'))
    .filter(name => name.endsWith('.ts') && !name.endsWith('.test.ts'))
    .map(name => `api/${name}`),
];

/** Imports that are not relative: packages such as react-dom would break the other client. */
function packageImports(source: string): string[] {
  return [...source.matchAll(/^\s*import[^'"]*['"]([^'"]+)['"]/gm)]
    .map(match => match[1])
    .filter(specifier => !specifier.startsWith('.'));
}

test('a package import is detected', () => {
  expect(packageImports("import { Link } from 'react-router-dom';\nimport { api } from './client';"))
    .toEqual(['react-router-dom']);
});

test.each(sharedModules)('shared module %s imports only other shared modules', file => {
  expect(packageImports(readFileSync(path.join(sharedSrc, file), 'utf8'))).toEqual([]);
});
