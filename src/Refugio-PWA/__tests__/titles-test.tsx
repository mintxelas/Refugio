import { readdirSync } from 'node:fs';
import path from 'node:path';

// Every screen pushed over the tabs needs a Spanish header title: without one the header shows
// the route file name (dogs/[id]/index) while the screen loads.
const appDir = path.resolve(__dirname, '../src/app/(app)');
const layout = require('node:fs').readFileSync(path.join(appDir, '_layout.tsx'), 'utf8') as string;

function routes(dir: string, prefix = ''): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap(entry => {
    if (entry.isDirectory()) return entry.name.startsWith('(') ? [] : routes(path.join(dir, entry.name), `${prefix}${entry.name}/`);
    const name = entry.name.replace(/\.tsx$/, '');
    return name === '_layout' ? [] : [`${prefix}${name}`];
  });
}

test.each(routes(appDir))('%s has a header title', route => {
  expect(layout).toContain(`['${route}', '`);
});
