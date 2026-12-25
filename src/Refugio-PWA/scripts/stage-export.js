// Copies the web export into e2e/.server/wwwroot/m, the web root the e2e server serves it from.
// A throwaway web root keeps the photos the tests upload out of Refugio.Web/wwwroot.
const { cpSync, rmSync } = require('node:fs');
const path = require('node:path');

const target = path.resolve(__dirname, '../e2e/.server/wwwroot/m');
rmSync(target, { recursive: true, force: true });
cpSync(path.resolve(__dirname, '../dist'), target, { recursive: true });
console.log(`Staged PWA export into ${target}`);
