# Host facts

Output of `eng/host-facts.sh`, 2026-12-30.

## System

| Check | Result |
|---|---|
| Release | ubuntu 26.04 |
| Kernel | 7.0.0-56-generic |
| glibc | 2.43-2ubuntu2.9 |
| systemd | 259.9-0ubuntu0.1 |
| RAM | 15.3 GiB |
| Swap | zram0 |
| earlyoom | active |
| `sudo` is | /usr/bin/sudo.ws |

## Sandbox

| Check | Result |
|---|---|
| Bubblewrap | 0.11.1-1ubuntu0.3 |
| AppArmor | Y |
| Restriction of unprivileged user namespaces | 1 |
| Owner and mode of `/usr/bin/bwrap` | root 755 |
| Inside the sandbox: label | `bwrap//&unpriv_bwrap (enforce)` |
| Inside the sandbox: caps | `none` |
| Inside the sandbox: net | `lo` |
| Inside the sandbox: root | `read-only` |
| Inside the sandbox: visible | `none` |

## Limits for user scopes

| Check | Result |
|---|---|
| cgroup | v2 |
| Controllers of the user manager | cpuset cpu io memory pids |
| User scope starts | yes |
| Memory limit works (64 MiB, no swap) | yes |
| Task limit works (8) | yes |
| Exit code of a sandboxed program over the memory limit | 137 |

## Logs

| Check | Result |
|---|---|
| Member of `systemd-journal` | no |
| Member of `adm` | no |
| `kernel.dmesg_restrict` | 1 |
| Kernel messages of this boot readable | no |
| Exit code of `journalctl -k -b -o json`, with `--system` | 0, 1 |

## Disk

| Check | Result |
|---|---|
| `/` | btrfs, subvolume `/@` |
| `/home` | btrfs, subvolume `/@home` |
| `/var/log` | btrfs, subvolume `/@log` |
| `/var/lib/flatpak` | btrfs, subvolume `/@flatpak` |
| `/.snapshots` | btrfs, subvolume `/@snapshots` |
| `/boot` | ext4 |
| `/boot/efi` | vfat |
| `workstation-snapshot` | yes |
| Snapshots by label | 5 x apt, 1 x manual, 0 x pre-reinstall, 1 x other; 1 with unusual characters |
| `etc-baseline.sha256` readable | no, there is no such file |

## Displays

| Check | Result |
|---|---|
| `card1-DP-1` | disconnected, disabled, 0 modes, 3840x2160: no, EDID 0 bytes |
| `card1-DP-2` | connected, enabled, 20 modes, 3840x2160: yes, EDID 256 bytes |
| `card1-HDMI-A-1` | connected, enabled, 20 modes, 3840x2160: no, EDID 256 bytes |
| `card1-eDP-1` | connected, disabled, 2 modes, 3840x2160: yes, EDID 256 bytes |
| `/dev/dri/card1` readable and writable for this user | yes |
