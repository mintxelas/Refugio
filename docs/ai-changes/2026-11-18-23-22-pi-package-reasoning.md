# Reasoning: Raspberry Pi 5 package

1. "As always" → looked for the established recipe: the `publish-pi/` output dir (gitignored in commit `3e5f422`) and
   `docs/ai-changes/2026-06-08-22-11-linux-package-*` (self-contained publish + systemd unit + zip). The Pi 5 is `linux-arm64`.
2. Ran `dotnet publish src/Refugio.Web -c Release -r linux-arm64 --self-contained true -o publish-pi/refugio`.
   The csproj `BuildClientApp` target runs `npm ci && npm run build` and copies `dist/`.
3. Inspected the output before zipping and found untracked dev uploads under `wwwroot/` (they get published as content).
   Removed `photos/` and `branding/` so unzipping can't clobber production files. Kept the tracked `favicon.png` and `dogs/1.png`.
4. Added a reference `refugio.service`: `ASPNETCORE_ENVIRONMENT=Production`, bound to localhost:5110 behind the reverse proxy,
   which the forwarded-headers loopback trust expects.
5. Zipped with `tar.exe -a`. The first attempt used Windows PowerShell `Compress-Archive`, which produced `\` entry names.
   Info-ZIP warns about those and other tools treat them as literal file names.

Rejected: a framework-dependent build (needs .NET on the Pi); changing the csproj now (not requested; left as a follow-up).
