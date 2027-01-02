# LocalAI Diagnostics

LocalAI Diagnostics is a diagnostic tool for one reproducible Ubuntu workstation. The program is called `local-agent`. It reads a plan, collects evidence with registered read-only collectors, applies rules to derive findings, and writes a report. It works offline and without privileges. The operator decides what leaves the machine and what changes on it.

**Status: early.** The program can check a plan and show what it would run (`validate`), and it can show its capabilities (`collectors list`, `collectors show`). It does not collect anything yet. To build it, see [development](docs/development.md).

```
problem ─▶ Claude writes a plan ─▶ operator runs it ─▶ evidence, findings, report
                 ▲                                              │
                 └────────── reviewed, redacted export ◀────────┘
```

Start with the review. The other documents give the details.

| Document | Content |
|---|---|
| [Review](docs/architecture/review.md) | the decisions, and the questions that are still open |
| [Architecture](docs/architecture/overview.md) | the parts, their boundaries, the sessions, and the repository |
| [Contracts](docs/architecture/contracts.md), [command line](docs/architecture/cli.md) | the specification |
| [Threat model](docs/security/threat-model.md) | what the design protects, how it does that, and what it does not protect |
| [Roadmap](docs/roadmap.md), [prompts](prompts/README.md) | the milestones and their briefs |
| [Decisions](docs/ADR/README.md) | the architecture decision records (ADRs), and when each one is necessary |
| [Design questions](docs/architecture/design-questions.md), [verified facts](docs/architecture/verified-facts.md) | the alternatives, and the facts that we checked |

The project has no connection with LocalAI, the inference server.

The license is [MIT](LICENSE).
