# Refugio PWA

The phone version of the Refugio web SPA: an Expo (React Native) app exported for the web only and
served by the .NET app at `/m`. Design and tasks: `openspec/changes/refugio-pwa/`.

It imports the SPA's `types.ts`, `labels.ts`, `format.ts`, `dates.ts` and `api/*.ts` through the
`@shared/*` alias: one source of truth for the wire contract. Do not copy them here.

## Commands

| Command | What it does |
|---|---|
| `npm start` | Metro dev server on `http://localhost:8081/m`. Proxies `/api` and image paths to the backend on `localhost:5110` (start it with `dotnet run` in `src/Refugio.Web`). |
| `npm test` | Jest + React Native Testing Library. |
| `npm run check:all` | Type-check and test both clients: the web SPA and this PWA. Run it after touching a shared module. |
| `npm run e2e` | Export, stage into `e2e/.server/wwwroot/m` (the e2e server's throwaway web root), build the backend, then Playwright on iPhone and Pixel profiles under the production CSP. |
| `npm run export` | Web export into `dist/`. `deploy/build-pi.ps1` does this for the Pi package. |

`scripts/generate-icons.ps1` redraws the install icons in `public/`.
