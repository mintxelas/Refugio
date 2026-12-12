# Deploying Refugio to a Raspberry Pi

Target: Raspberry Pi 4/5, 64-bit OS (linux-arm64). The package is self-contained: no .NET install needed on the Pi.

## Build (on the dev machine)

```powershell
./deploy/build-pi.ps1
```

Output: `publish-pi/refugio-linux-arm64.zip` (git-ignored). It holds the .NET app, the compiled React SPA
(`ClientApp/dist`) and `refugio.service`. It never holds `shelter.db`, `wwwroot/photos` or `wwwroot/branding`,
so unzipping over a running install keeps data and uploads.

## First install (on the Pi)

```bash
sudo mkdir -p /opt/refugio
sudo unzip refugio-linux-arm64.zip -d /opt/refugio
sudo chmod +x /opt/refugio/Refugio.Web
sudo chown -R www-data:www-data /opt/refugio
sudo cp /opt/refugio/refugio.service /etc/systemd/system/
# Fresh database only: uncomment Seed__ManagerPassword in the unit and set a real password.
sudo systemctl daemon-reload
sudo systemctl enable --now refugio
```

The app listens on `http://localhost:5110`. Production cookies are `Secure`, so put an HTTPS reverse
proxy (Caddy, nginx) in front on the same Pi. It must send `X-Forwarded-For` and `X-Forwarded-Proto`.

First login on a fresh database: `elena@havensanctuary.org` with the seed password. Change it at once.

## Update

```bash
sudo systemctl stop refugio
sudo unzip -o refugio-linux-arm64.zip -d /opt/refugio
sudo chmod +x /opt/refugio/Refugio.Web
sudo chown -R www-data:www-data /opt/refugio
sudo systemctl start refugio
```

Migrations run at startup. Everyone is logged out only when the release changes auth.

## Back up

Copy `/opt/refugio/shelter.db` and `/opt/refugio/wwwroot/photos`, `/opt/refugio/wwwroot/branding`.
Stop the service first, or use `sqlite3 shelter.db ".backup copy.db"`.

## Troubleshoot

```bash
journalctl -u refugio -f
```
