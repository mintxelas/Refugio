# Summary: Raspberry Pi 5 package (security-hardening release)

## What changed
- Built `publish-pi/refugio-linux-arm64.zip` (52 MB, 385 entries): a self-contained `linux-arm64` publish of `main` at `511752b`.
  It contains the compiled React SPA (`ClientApp/dist`) and a reference `refugio.service`.
- No source changes.

## Why
To deploy the security-hardening release to the Pi.

## Side effects / follow-up
- **Local dev data removed from the package:** `wwwroot/photos/` and `wwwroot/branding/` (local uploads and the dev logo).
  Shipping them would overwrite production uploads and the logo on unzip. They are left out of the zip, but `dotnet publish` still copies them. Durable fix: in the csproj, set
  `<Content Update="wwwroot\photos\**;wwwroot\branding\**" CopyToPublishDirectory="Never" />`.
- **No `shelter.db` in the package**, so the production DB stays untouched.
- Deploy steps: stop the service, unzip over `/opt/refugio`, `chmod +x /opt/refugio/Refugio.Web`, then start the service. A zip does not keep the exec bit.
- **Change the `elena@havensanctuary.org` password** if it is still `shelter123`. Everyone is logged out once after this release.
- `Seed__ManagerPassword` is only needed for a brand-new empty DB.
- Build warning: jsdom (dev dependency) wants Node >= 24.15 and the local Node is 24.14.1. The warning comes from build tooling only and the build succeeded.

## Review checklist
- [ ] `unzip -l` shows forward-slash paths. It was built with `tar.exe`, because Windows PowerShell `Compress-Archive` writes backslashes.
- [ ] `ClientApp/dist/index.html` references `index-DcJdHCLl.js` / `index-DRu1i0dO.css` and has no CDN script.
- [ ] The existing Pi systemd unit still matches. The bundled `refugio.service` is for reference only.
