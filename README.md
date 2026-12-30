# LocalAI Diagnostics

A diagnostic tool for one reproducible Ubuntu workstation. It takes a plan, collects evidence with registered read-only collectors, derives findings by rules, and writes a report. It works offline and without privileges. The operator decides what leaves the machine and what changes on it.

**Status: design.** Nothing is implemented yet.

```
problem ─▶ Claude writes a plan ─▶ operator runs it ─▶ evidence, findings, report
                 ▲                                              │
                 └────────── reviewed, redacted export ◀────────┘
```

| Read | For |
|---|---|
| [Review](docs/architecture/review.md) | what was decided, and what is still open: **start here** |
| [Architecture](docs/architecture/overview.md) | parts, boundaries, sessions, repository |
| [Contracts](docs/architecture/contracts.md), [command line](docs/architecture/cli.md) | the specification |
| [Threat model](docs/security/threat-model.md) | what is protected, how, and what is not |
| [Roadmap](docs/roadmap.md), [prompts](prompts/README.md) | milestones and their briefs |
| [Decisions](docs/ADR/README.md) | the ADRs and when each is needed |
| [Design questions](docs/architecture/design-questions.md), [verified facts](docs/architecture/verified-facts.md) | alternatives, and what was checked |

The project has nothing to do with the inference server LocalAI. The program is called `local-agent`.
