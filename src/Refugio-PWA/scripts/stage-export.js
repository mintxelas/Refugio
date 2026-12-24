// Copies the web export into Refugio.Web/wwwroot/m, where the .NET app serves it (as in production).
const { cpSync, rmSync } = require('node:fs');
const path = require('node:path');

const target = path.resolve(__dirname, '../../Refugio.Web/wwwroot/m');
rmSync(target, { recursive: true, force: true });
cpSync(path.resolve(__dirname, '../dist'), target, { recursive: true });
console.log(`Staged PWA export into ${target}`);
