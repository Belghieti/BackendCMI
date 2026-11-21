> 🏢 **CMI RESPONSIBILITY — host / infrastructure.** Not the B3G deployment; **hand this off to the CMI infra/ops team**. See [RESPONSIBILITY-SPLIT.md](../../RESPONSIBILITY-SPLIT.md).

# Not-our-code · Host OpenSSH (patch + harden)

**Closes:** 42046 (regreSSHion, **critical**), 38904 (ssh-agent RCE, **critical**), 38919, 38968, 38928, 38984 (Terrapin), 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259, 42017, 38047, 38050.
**Owner:** Server-Infra · **Where:** host `172.16.2.39` (no IaC in repo) · **Effort:** Easy (~1h)
**Config artifact:** [`../../artifacts/sshd_hardening.conf`](../../artifacts/sshd_hardening.conf)

## Why none of this is in the repo
Confirmed: no Dockerfile installs/exposes sshd, and there's no Ansible/Terraform/cloud-init/`sshd_config` anywhere in the repo. This is the **host OS** SSH daemon on port 22. (The only `ssh` token in repo infra is GitLab's internal `gitlab_shell_ssh_port=2222` in `etc/jenkins/docker-compose.jenkins.yml` — unrelated.)

## What these findings really are
- **42046 regreSSHion** — a bug in the SSH *server*; patching fixes it. Real unauth pre-auth RCE → root, but hard to weaponize on 64-bit.
- **38904 ssh-agent** — only bites when you SSH *out* with **agent forwarding** to a malicious host (reverse direction); patch **and** disable forwarding.
- The rest are mostly **stale-version banner matches**, several **client-side or disputed** (38919, 38900, 38903 ≈ false positives) — all cleared by the version bump.

## Steps (run on the host)
```bash
# 1) Patch — clears the bulk including both criticals and Terrapin (via strict-KEX on 9.6+)
sudo apt-get update
sudo apt-get install --only-upgrade openssh-server
ssh -V                       # expect a patched 9.x build
sudo sshd -t
sudo systemctl restart ssh   # keep a second session open!

# 2) Harden — installs the drop-in (agent-forwarding off, modern KEX/ciphers/MACs, no SHA1, no X11)
sudo cp /etc/ssh/sshd_config /etc/ssh/sshd_config.bak.$(date +%F)
sudo install -m 0644 sshd_hardening.conf /etc/ssh/sshd_config.d/99-cmibills-hardening.conf
sudo sshd -t && sudo systemctl reload ssh
```

⚠️ The drop-in keeps `PasswordAuthentication no` **commented** — enable it only after confirming key-based login for every admin. Test a fresh login from a **second** terminal before closing your current one.

## Restrict the door (covers 42017)
Limit port 22 to the admin/bastion CIDR — see [`03-host-firewall-mcp-ci.md`](03-host-firewall-mcp-ci.md) / [`../../artifacts/ufw-host-firewall.sh`](../../artifacts/ufw-host-firewall.sh).

## 2026-dated CVEs (39008, etc.)
Likely banner/pending-vendor items. After patching, compare the installed version to each advisory; for any with no published fix, **record the version + track the Ubuntu USN** and file a documented pending-vendor exception with the QSA.

## PCI auditability (optional, can live in repo)
To satisfy PCI Req 2.2 config-standards, optionally commit the hardened `sshd_config` drop-in + this runbook under `etc/host-hardening/ssh/` (or a small Ansible role). It documents the standard but does **not** remediate by itself — it still must be applied on the host.

## Verify
`ssh-audit 172.16.2.39` (or `ssh -Q kex`) shows no CBC/chacha-poly Terrapin combos and no ssh-rsa(SHA1); re-scan clears the SSH cluster.
