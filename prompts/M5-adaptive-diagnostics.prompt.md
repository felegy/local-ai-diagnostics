# M5 · Adaptive diagnostics

**Objective:** The model may ask for a few more registered collectors, and policy decides.

**Needs:** M4, with its benchmark passed · **ADRs:** 0017, 0024, 0035

Refine this brief with the results of M4 before any code.

## Scope

In: a bounded loop of request, policy, collection, new facts, next request. Out: free parameters, `host` collectors, changes of any kind, a loop without `--analyze`.

## Rules

- At most 3 rounds and 4 extra collector calls, on top of the steps of the plan. Limits per collector as before, 300 s for the whole session.
- A request has no parameters, or values that already appear in the facts (for example a connector name). The core offers these values in the narrowed schema and compares them again.
- Same capability and parameters twice: ends the loop. An invalid answer: ends the loop. No new facts since the last round: ends the loop.
- Only `native` and `sandboxed` capabilities, and only up to the sensitivity that the operator accepted for this session. A higher one becomes a suggestion in the report.
- Each request is recorded with its reason, the decision and the rule that made it.

## Tests

A prepared model program that always asks for the same thing, alternates between two, asks for unknown ids, asks for a more sensitive capability, repeats instructions found in a log line, or answers after the time limit. Each ends within the limits, and the report says why the loop ended.

## Acceptance

- [ ] No sequence of answers causes more than 4 extra calls or a capability that `collectors list` does not show.
- [ ] The benchmark of M4 with and without the loop: more right causes, or the loop stays off by default.
- [ ] The report shows which evidence was collected because the model asked.

## Stop and ask when

- a useful request would need a parameter that is not in the facts. That is a new capability, not a freer model.
