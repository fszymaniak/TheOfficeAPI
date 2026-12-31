# Deploying to Mikrus

`.github/workflows/cd.yaml` deploys `main` after CI passes. It can also be started manually from the Actions tab.

1. GitHub Actions builds a self-contained package, so the server does not need .NET.
2. `theofficeapi-deploy` on the server starts the new release on a spare port. If it does not respond, the live version is left alone.
3. The script switches the `theofficeapi` systemd service to the new release and rolls back if it is unhealthy.
4. E2E tests run through an SSH tunnel, then the public address is checked. A failure here marks the run as failed but does not roll back.

Nginx on the server forwards the public port to `localhost:5000`. Releases are stored in `/opt/theofficeapi/releases`; the newest three are kept.

## Initial setup

Run steps 1 and 2 on your own computer.

1. Create a key used only for deployments:

   ```bash
   ssh-keygen -t ed25519 -N "" -C github-deploy -f mikrus_deploy
   ```

2. Save the server's host key, then compare its fingerprint with the output of `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub` on the server:

   ```bash
   ssh-keyscan -t ed25519 -p SSH_PORT HOST > mikrus_known_hosts
   ssh-keygen -lf mikrus_known_hosts
   ```

3. On the server, as root, run the setup script with the content of `mikrus_deploy.pub`:

   ```bash
   curl -fsSLO https://raw.githubusercontent.com/fszymaniak/TheOfficeAPI/main/scripts/mikrus/setup.sh
   bash setup.sh "ssh-ed25519 AAAA... github-deploy"
   ```

4. In the repository settings, under **Secrets and variables > Actions**, add:

   | Type | Name | Value |
   |------|------|-------|
   | Secret | `MIKRUS_HOST` | Server address used for SSH |
   | Secret | `MIKRUS_SSH_PORT` | SSH port |
   | Secret | `MIKRUS_SSH_KEY` | Content of `mikrus_deploy` (the private key) |
   | Secret | `MIKRUS_KNOWN_HOSTS` | Content of `mikrus_known_hosts` |
   | Variable | `API_BASE_URL` | Public address, e.g. `http://HOST:20185` |

5. Run the CD workflow. Do this soon after step 3: until the first deployment, the service cannot start again after a restart.

The key can only run the deploy script and reach the application's port. It does not give access to a shell.

## Troubleshooting

```bash
systemctl status theofficeapi
journalctl -u theofficeapi -n 50
readlink /opt/theofficeapi/current
```

To return to the service definition from before the setup:

```bash
cp /root/theofficeapi.service.old /etc/systemd/system/theofficeapi.service
systemctl daemon-reload && systemctl restart theofficeapi
```
