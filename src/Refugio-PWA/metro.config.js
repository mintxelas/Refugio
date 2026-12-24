const path = require('node:path');
const { getDefaultConfig } = require('expo/metro-config');
const { withBackendProxy } = require('./dev-proxy');

// The web SPA's contract and API modules are the single source of truth; Metro must see them.
const sharedSrc = path.resolve(__dirname, '../Refugio.Web/ClientApp/src');

const config = getDefaultConfig(__dirname);
config.watchFolders = [...(config.watchFolders ?? []), sharedSrc];
config.server.enhanceMiddleware = withBackendProxy;

module.exports = config;
