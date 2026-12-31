#!/bin/bash
# One-time server setup for deployments from GitHub Actions.
# Usage (as root): bash setup.sh "ssh-ed25519 AAAA... comment"
#
# Safe to run again. The running application is not touched: the new service
# definition takes effect on the first deployment.
set -euo pipefail

PUBLIC_KEY="${1:-}"
BASE=/opt/theofficeapi
UNIT=/etc/systemd/system/theofficeapi.service

fail() { echo "ERROR: $*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || fail "run as root"
[[ $PUBLIC_KEY =~ ^ssh-ed25519\ [A-Za-z0-9+/=]+(\ [A-Za-z0-9@._-]+)?$ ]] \
    || fail "pass the PUBLIC ed25519 key (the .pub file) in quotes"
[[ $(uname -m) == x86_64 ]] || fail "the workflow builds for x86_64, this is $(uname -m)"
for tool in sudo curl flock tar visudo; do
    command -v "$tool" >/dev/null || fail "missing command: $tool"
done

# The application runs as "theofficeapi"; "deploy" can only publish releases
id theofficeapi &>/dev/null || useradd --system --no-create-home --shell /usr/sbin/nologin theofficeapi
id deploy &>/dev/null || useradd --create-home --shell /bin/bash deploy
install -d -o deploy -g deploy -m 755 "$BASE" "$BASE/releases"

cat > /usr/local/bin/theofficeapi-deploy <<'DEPLOY'
#!/bin/bash
# Forced SSH command: "deploy <commit sha>" with a .tar.gz release on stdin.
set -euo pipefail
umask 022

BASE=/opt/theofficeapi
CHECK_PORT=5099

read -r action sha extra <<<"${SSH_ORIGINAL_COMMAND:-}" || true
if [[ $action != deploy || ! $sha =~ ^[0-9a-f]{40}$ || -n $extra ]]; then
    echo "Usage: deploy <commit sha> < release.tar.gz" >&2
    exit 2
fi

exec 9>"$BASE/.lock"
flock -w 120 9 || { echo "Another deployment is running" >&2; exit 1; }

healthy() {
    for _ in {1..30}; do
        if curl -fsS -m 5 -o /dev/null "http://localhost:$1/api/v0/health/live" 2>/dev/null &&
           curl -fsS -m 5 -o /dev/null "http://localhost:$1/swagger/index.html" 2>/dev/null; then
            return 0
        fi
        sleep 1
    done
    return 1
}

activate() {
    ln -sfn "$1" "$BASE/current.new"
    mv -T "$BASE/current.new" "$BASE/current"
    sudo -n /usr/bin/systemctl restart theofficeapi || true
}

release="$BASE/releases/$(date +%Y%m%d%H%M%S)-${sha:0:12}"
previous=$(readlink "$BASE/current" || true)
mkdir "$release"
if ! tar -xzf - -C "$release" || [[ ! -x $release/TheOfficeAPI ]]; then
    rm -rf "$release"
    echo "Invalid release archive" >&2
    exit 1
fi

# Try the release on a spare port before touching the live service
log=$(mktemp)
(cd "$release" && ASPNETCORE_ENVIRONMENT=Production PORT=$CHECK_PORT exec ./TheOfficeAPI) >"$log" 2>&1 9>&- &
pid=$!
ok=true
healthy $CHECK_PORT && kill -0 $pid 2>/dev/null || ok=false
kill $pid 2>/dev/null || true
wait $pid 2>/dev/null || true
if ! $ok; then
    echo "Release does not start; the live version was not changed:" >&2
    tail -n 20 "$log" >&2
    rm -rf "$release" "$log"
    exit 1
fi
rm -f "$log"

activate "$release"
if ! healthy 5000; then
    echo "Release is unhealthy after activation" >&2
    if [[ -n $previous ]]; then
        activate "$previous"
        healthy 5000 && echo "Rolled back to $previous" >&2 || echo "ROLLBACK FAILED" >&2
        rm -rf "$release"
    fi
    exit 1
fi

# Keep the three newest releases
find "$BASE/releases" -mindepth 1 -maxdepth 1 -type d | sort -r | tail -n +4 | while read -r old; do
    [[ $old == "$previous" ]] || rm -rf "$old"
done
echo "Deployed $sha"
DEPLOY
chmod 755 /usr/local/bin/theofficeapi-deploy

# deploy may restart this one service and nothing else
sudoers=$(mktemp)
echo 'deploy ALL=(root) NOPASSWD: /usr/bin/systemctl restart theofficeapi' > "$sudoers"
visudo -cqf "$sudoers"
install -m 440 "$sudoers" /etc/sudoers.d/theofficeapi-deploy
rm -f "$sudoers"

# The key can only run the deploy script and reach the application's port
install -d -o deploy -g deploy -m 700 /home/deploy/.ssh
echo "restrict,port-forwarding,permitopen=\"localhost:5000\",command=\"/usr/local/bin/theofficeapi-deploy\" $PUBLIC_KEY" \
    > /home/deploy/.ssh/authorized_keys
chown deploy:deploy /home/deploy/.ssh/authorized_keys
chmod 600 /home/deploy/.ssh/authorized_keys

current=$(systemctl show -p FragmentPath --value theofficeapi)
if [[ -n $current && ! -e /root/theofficeapi.service.old ]]; then
    cp "$current" /root/theofficeapi.service.old
    echo "Previous service definition saved to /root/theofficeapi.service.old"
fi
cat > "$UNIT" <<EOF
[Unit]
Description=TheOfficeAPI
After=network.target

[Service]
User=theofficeapi
WorkingDirectory=$BASE/current
ExecStart=$BASE/current/TheOfficeAPI
Restart=always
RestartSec=10
NoNewPrivileges=yes
Environment=ASPNETCORE_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
EOF
systemctl daemon-reload
systemctl enable theofficeapi >/dev/null 2>&1

echo "Done. Run the CD workflow now: the service cannot restart until the first deployment."
