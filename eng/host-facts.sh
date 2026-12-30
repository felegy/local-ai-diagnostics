#!/usr/bin/env bash
# Checks the assumptions of docs/architecture/verified-facts.md on the real machine.
#
#   eng/host-facts.sh > docs/host-facts.md
#
# Connect the external display first if the report should say something about it.
#
# Read-only, without root, without network. Prints no host name, user name, serial number, UUID or address, so the
# output can be committed. It starts a few short test scopes in the user's systemd and one sandbox; all end at once.
set -uo pipefail
export LC_ALL=C.UTF-8

row() { printf '| %s | %s |\n' "$1" "${2:-none}"; }
section() { printf '\n## %s\n\n| Check | Result |\n|---|---|\n' "$1"; }
have() { command -v "$1" >/dev/null 2>&1; }
first() { head -n 1 2>/dev/null || true; }
value() { if [[ -r $1 ]]; then first <"$1"; else echo "not readable"; fi; }
package() { dpkg-query -W -f='${Version}' "$1" 2>/dev/null || echo "not installed"; }
readable() {
  if [[ -r $1 ]]; then echo "yes"
  elif [[ -e $1 ]]; then echo "no, permission denied"
  elif [[ -x ${1%/*} ]]; then echo "no, there is no such file"
  elif [[ -d ${1%/*} ]]; then echo "no, its directory is closed"
  else echo "no, its directory does not exist"; fi
}

[[ $(id -u) -ne 0 ]] || { echo "run this as the desktop user, not as root" >&2; exit 2; }

echo "# Host facts"
echo
echo "Output of \`eng/host-facts.sh\`, $(date -u +%F)."

section "System"
# shellcheck disable=SC1091
row "Release" "$(. /etc/os-release && echo "$ID $VERSION_ID")"
row "Kernel" "$(uname -r)"
row "glibc" "$(package libc6)"
row "systemd" "$(package systemd)"
row "RAM" "$(awk '/^MemTotal/ {printf "%.1f GiB", $2/1048576}' /proc/meminfo)"
row "Swap" "$(awk 'NR>1 {n=split($1,p,"/"); printf "%s%s", s, p[n]; s=", "}' /proc/swaps)"
row "earlyoom" "$(systemctl is-active earlyoom 2>/dev/null | first)"
row "\`sudo\` is" "$(have sudo && readlink -f "$(command -v sudo)")"

section "Sandbox"
bwrap=/usr/bin/bwrap
# The collector profile of docs/security/threat-model.md.
box=("$bwrap" --unshare-user --unshare-pid --unshare-ipc --unshare-net --unshare-uts --unshare-cgroup-try
  --disable-userns --cap-drop ALL --new-session --die-with-parent
  --clearenv --setenv LC_ALL C.UTF-8 --setenv PATH /usr/bin --hostname sandbox
  --ro-bind /usr /usr --symlink usr/bin /bin --symlink usr/lib /lib --symlink usr/lib64 /lib64
  --proc /proc --dev /dev --size 1048576 --tmpfs /dev/shm --size 16777216 --tmpfs /tmp
  --remount-ro / --chdir / --)
row "Bubblewrap" "$(package bubblewrap)"
row "AppArmor" "$(value /sys/module/apparmor/parameters/enabled)"
row "Restriction of unprivileged user namespaces" "$(value /proc/sys/kernel/apparmor_restrict_unprivileged_userns)"
if [[ -x $bwrap ]]; then
  row "Owner and mode of \`$bwrap\`" "$(stat -c '%U %a' "$bwrap")"
  # shellcheck disable=SC2016
  probe='echo "label $(cat /proc/self/attr/current 2>/dev/null || echo none)"
    grep -q "^CapEff:[[:space:]]*0*$" /proc/self/status && echo "caps none" || echo "caps PRESENT"
    [ "$(tail -n +3 /proc/net/dev | cut -d: -f1 | tr -d " ")" = lo ] && echo "net lo" || echo "net MORE THAN LO"
    (echo x >/probe) 2>/dev/null && echo "root WRITABLE" || echo "root read-only"
    seen=; for p in /home /root /run /etc /sys /var /boot; do [ -e "$p" ] && seen="$seen $p"; done; echo "visible${seen:- none}"'
  if out=$("${box[@]}" /bin/sh -c "$probe" 2>&1); then
    while read -r key text; do row "Inside the sandbox: $key" "\`$text\`"; done <<<"$out"
  else
    row "Sandbox" "**does not start:** \`$(first <<<"$out")\`"
  fi
else
  row "Sandbox" "no $bwrap"
fi

section "Limits for user scopes"
row "cgroup" "$([[ -r /sys/fs/cgroup/cgroup.controllers ]] && echo v2 || echo "not v2")"
uid=$(id -u)
row "Controllers of the user manager" "$(value "/sys/fs/cgroup/user.slice/user-$uid.slice/user@$uid.service/cgroup.controllers")"
# Without --expand-environment=no systemd-run replaces ${...} in the arguments before the shell sees them.
scope() { systemd-run --user --scope --quiet --collect --expand-environment=no "$@" 2>/dev/null; }
if have systemd-run && scope -- true; then
  row "User scope starts" "yes"
  # Each limit is tried against a control run without it: only "works without, fails with" proves the limit.
  # shellcheck disable=SC2016
  big='x=$(head -c 200000000 /dev/zero | tr "\0" x); echo "${#x}"'
  if [[ $(scope -- sh -c "$big") != 200000000 ]]; then r="unknown, the control run failed"
  elif [[ $(scope -p MemoryMax=64M -p MemorySwapMax=0 -- sh -c "$big") == 200000000 ]]; then r="**no**"
  else r=yes; fi
  row "Memory limit works (64 MiB, no swap)" "$r"
  forks='for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20; do sleep 1 & done; echo all'
  if [[ $(scope -- sh -c "$forks") != all ]]; then r="unknown, the control run failed"
  elif [[ $(scope -p TasksMax=8 -- sh -c "$forks") == all ]]; then r="**no**"
  else r=yes; fi
  row "Task limit works (8)" "$r"
  # The whole chain of a collector: scope, limits, sandbox, program. A memory kill has to end all of it, always with 137.
  if [[ $(scope -- "${box[@]}" /bin/sh -c "$big") != 200000000 ]]; then r="unknown, the control run failed"
  else
    { scope -p MemoryMax=64M -p MemorySwapMax=0 -p OOMPolicy=kill -- "${box[@]}" /bin/sh -c "$big" >/dev/null; r=$?; } 2>/dev/null
  fi
  row "Exit code of a sandboxed program over the memory limit" "$r"
else
  row "User scope starts" "**no**"
fi

section "Logs"
groups=" $(id -Gn) "
row "Member of \`systemd-journal\`" "$([[ $groups == *" systemd-journal "* ]] && echo yes || echo no)"
row "Member of \`adm\`" "$([[ $groups == *" adm "* ]] && echo yes || echo no)"
row "\`kernel.dmesg_restrict\`" "$(value /proc/sys/kernel/dmesg_restrict)"
row "Kernel messages of this boot readable" "$([[ -n $(journalctl -k -b -n 1 -q -o cat 2>/dev/null) ]] && echo yes || echo no)"
# JSON output hides a refusal. Only with --system does it show in the exit code.
row "Exit code of \`journalctl -k -b -o json\`, with \`--system\`" "$(journalctl -k -b -n 1 -o json >/dev/null 2>&1; echo -n "$?, "; journalctl --system -k -b -n 1 -o json >/dev/null 2>&1; echo $?)"

section "Disk"
for m in / /home /var/log /var/lib/flatpak /.snapshots /boot /boot/efi; do
  fs=$(findmnt -no FSTYPE "$m" 2>/dev/null | first)
  sub=$(findmnt -no OPTIONS "$m" 2>/dev/null | tr ',' '\n' | sed -n 's/^subvol=//p' | first)
  row "\`$m\`" "${fs:-not a mount point}${sub:+, subvolume \`$sub\`}"
done
row "\`workstation-snapshot\`" "$([[ -x /usr/local/sbin/workstation-snapshot ]] && echo yes || echo no)"
# A label is free text of the operator. Only the labels of the image's own scripts are printed, the others are counted.
snapshots() {
  local name apt=0 manual=0 reinstall=0 other=0 unusual=0
  while IFS= read -r -d '' name; do
    [[ $name =~ ^[0-9]{8}-[0-9]{6}-[A-Za-z0-9._-]+$ ]] || unusual=$((unusual + 1))
    case ${name#????????-??????-} in
      apt) apt=$((apt + 1)) ;;
      manual) manual=$((manual + 1)) ;;
      pre-reinstall) reinstall=$((reinstall + 1)) ;;
      *) other=$((other + 1)) ;;
    esac
  done < <(find /.snapshots -mindepth 1 -maxdepth 1 -type d -printf '%f\0' 2>/dev/null)
  echo "$apt x apt, $manual x manual, $reinstall x pre-reinstall, $other x other; $unusual with unusual characters"
}
row "Snapshots by label" "$(snapshots)"
row "\`etc-baseline.sha256\` readable" "$(readable /var/lib/workstation/etc-baseline.sha256)"

section "Displays"
found=0
for c in /sys/class/drm/card*-*; do
  [[ -r $c/status ]] || continue
  found=1
  modes=$(wc -l <"$c/modes" 2>/dev/null || echo 0)
  uhd=$(grep -c '^3840x2160$' "$c/modes" 2>/dev/null || true)
  row "\`${c##*/}\`" "$(first <"$c/status"), $(first <"$c/enabled"), $modes modes, 3840x2160: $([[ ${uhd:-0} -gt 0 ]] && echo yes || echo no), EDID $(wc -c <"$c/edid" 2>/dev/null || echo 0) bytes"
done
[[ $found -eq 1 ]] || row "Connectors" "none"
for d in /dev/dri/card*; do
  [[ -e $d ]] || continue
  row "\`$d\` readable and writable for this user" "$([[ -r $d && -w $d ]] && echo yes || echo no)"
done
