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
| Memory limit works (64 MiB, no swap) | unknown, the control run failed |
| Task limit works (8) | yes |

## Logs

| Check | Result |
|---|---|
| Member of `systemd-journal` | no |
| Member of `adm` | no |
| `kernel.dmesg_restrict` | 1 |
| Kernel messages of this boot readable | no |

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
| Snapshots by label | 5 x apt, 1 x manual, 1 x manual, |
| `etc-baseline.sha256` readable | no |

## Displays

| Check | Result |
|---|---|
| `card1-DP-1` | disconnected, disabled, 0 modes, 3840x2160: no, EDID 0 bytes |
| `card1-DP-2` | disconnected, disabled, 0 modes, 3840x2160: no, EDID 0 bytes |
| `card1-HDMI-A-1` | disconnected, disabled, 0 modes, 3840x2160: no, EDID 0 bytes |
| `card1-eDP-1` | connected, enabled, 2 modes, 3840x2160: yes, EDID 256 bytes |
| `/dev/dri/card1` readable and writable for this user | yes |
