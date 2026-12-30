#!/bin/bash
# Turns off signing in over ssh with a password, as every address on the internet is tried with
# thousands of them a day. Run as root by install.sh and install-site.sh; it changes nothing once its
# file is there, on a machine without an ssh server, or while nobody has a key to sign in with.
set -euo pipefail

CONF=/etc/ssh/sshd_config.d/10-dodmg-hardening.conf
[ -d /etc/ssh/sshd_config.d ] && command -v sshd >/dev/null && [ ! -e $CONF ] || exit 0
home=$(getent passwd "${SUDO_USER:-root}" | cut -d: -f6)
if ! grep -qE '^[^#]*(ssh-|ecdsa-|sk-)' "$home/.ssh/authorized_keys" 2>/dev/null; then
    echo "== ssh still takes passwords: ${SUDO_USER:-root} has no key here to sign in with instead" >&2
    exit 0
fi
cat > $CONF <<'SSH'
# Written by deploy/remote/keys-only-ssh.sh: keys only. Read before the other drop-ins, so it wins.
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin prohibit-password
SSH
chmod 644 $CONF
if ! sshd -t; then
    rm -f $CONF
    echo "== ssh still takes passwords: sshd refused the setting" >&2
    exit 0
fi
# (those signed in stay signed in; a socket-activated sshd that isn't running reads it when it starts)
systemctl try-reload-or-restart ssh 2>/dev/null || true
echo "== ssh takes keys only from now on ($CONF)"
