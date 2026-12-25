// Development only: Metro serves the PWA and forwards backend paths to the .NET app, so the browser
// stays on one origin (cookie and CSRF work as in production), as Vite does for the web SPA.
const http = require('node:http');

const BACKEND = { host: 'localhost', port: 5110 };
const BACKEND_PREFIXES = ['/api/', '/auth/', '/branding/', '/uploads/', '/dogs/', '/expenses/'];

/** @param {string} url */
function isBackendPath(url) {
  return BACKEND_PREFIXES.some(prefix => url.startsWith(prefix));
}

/** Metro `server.enhanceMiddleware`: proxy backend paths, leave the rest to Metro. */
function withBackendProxy(middleware) {
  return (req, res, next) => {
    if (!isBackendPath(req.url)) return middleware(req, res, next);
    const upstream = http.request(
      { ...BACKEND, path: req.url, method: req.method, headers: { ...req.headers, host: `${BACKEND.host}:${BACKEND.port}` } },
      answer => {
        res.writeHead(answer.statusCode, answer.headers);
        answer.pipe(res);
      });
    upstream.on('error', error => {
      res.statusCode = 502;
      res.end(`Backend not reachable at ${BACKEND.host}:${BACKEND.port}: ${error.message}`);
    });
    req.pipe(upstream);
  };
}

module.exports = { isBackendPath, withBackendProxy };
