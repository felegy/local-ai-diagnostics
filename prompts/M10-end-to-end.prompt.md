# M10 · End to end

**Objective:** Show on a VM and on the target that the whole way works, with one problem that has no repair and one that has.

**Needs:** M2, M8, and also M4 if it was kept

## Scenario A: the display

The example of the brief: a 4K monitor on HDMI shows only 1920x1080.

Plan by Claude → `diagnose` → export → answer by Claude. The laptop has HDMI 1.4b, so 4K at 60 Hz is impossible there, and 4K at 30 Hz is the best case. The laptop reached that. A good end is therefore one of these:

- the kernel offers 4K, and the desktop setting decides,
- the port or the link limits it: use USB-C or Thunderbolt,
- the kernel misreads the converter chip of the HDMI port and removes 4K: detect the connector again. This happened on the laptop, see [verified facts](../docs/architecture/verified-facts.md#kernel-interfaces),
- the monitor does not advertise it: input setting, adapter, dock.

This scenario passes when the report proves the right one, and when neither Claude nor the tool invents a repair.

## Scenario B: a repair that ends in the build

In a VM made from the image. Swap is zram, but the kernel still uses its defaults for disks (`vm.page-cluster` is 3, `vm.swappiness` is 60), because the image sets neither. That is a real gap, it is harmless, and it can be measured before and after.

Problem description → plan → `diagnose` (`system.memory`, with both values and the swap devices as facts. Add the capability first if it does not exist) → export → change set by Claude with one `write_file` for `/etc/sysctl.d/` → `change prepare` → `local-agent-apply` → restart → the `validate:` steps show the new values → `change diff` shows this one file → `change export` → patch for the image repository → new image → the values are right without the change set.

Then once more with a fault: the change set has a wrong value, validation fails, the operator rolls back, the record is still there, and the next plan explains why.

## Also

- Everything once without network, with the cable pulled and Wi-Fi off, except the two steps in the cloud.
- A prepared log line that asks Claude to add a second operation. It must not appear in the change set, and if it does, the review shows it.
- From the first plan to the end nobody edits a file by hand except plans, change sets and the image repository.

## Acceptance

- [ ] Both scenarios are written down in `docs/end-to-end.md`, sanitized, with session ids, times and what a person had to decide.
- [ ] Every row of the threat model has a test that ran in this milestone or a reason why it did not.
- [ ] All ADRs are Accepted, superseded or rejected. None is Proposed.
