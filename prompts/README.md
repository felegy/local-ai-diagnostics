# Prompts

One brief per milestone. They are written for a coding agent that has read [`CLAUDE.md`](../CLAUDE.md), and they are the only place with the tasks and acceptance criteria. Order and common rules: [roadmap](../docs/roadmap.md).

Claude Code:

```
/milestone M1
```

The skill checks the entry criteria, proposes the next slice and waits for the go-ahead. `/milestone M1 1.2` asks for one slice.

To work with subagents, start `/orchestrate M1 1.2`. The main session then only leads. It proposes a model for each task and waits for your approval.

Other agents, or without the skill: read [`AGENTS.md`](../AGENTS.md) and the [collaboration workflow](../docs/collaboration/agent-workflow.md) when working across agents. The workflow applies only after approval. The milestone rules still hold.

```
Read CLAUDE.md and prompts/M1-deterministic-core.prompt.md. Do slice 1.1 only.
Show me the plan first. Stop when its checks pass, and list what you did not verify.
```

M0 to M3 are ready to work with. M4 to M10 fix the goal, the limits and the acceptance criteria, but their slices get their details from what the earlier milestones teach. Refine a brief in its first pull request, before any code.

`BASE.prompt.md` in the root is the original brief of the project. Where it differs from the documents in `docs/`, the documents win. [The review](../docs/architecture/review.md) says why.
