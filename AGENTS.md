# MoneyManager

## Start and scope

- Read CONTEXTO.md in full once at the start of every session. Follow applicable instructions. Check git status and preserve user work.
- Before proposing or implementing changes, inspect relevant structure, dependencies, package scripts, source, tests and runtime behavior where feasible. Trace affected callers, side effects and existing implementations. Scale inspection to risk. Separate evidence from inference.
- Before coding, read the applicable sections of [engineering rules](docs/ENGINEERING.md) for C#, Blazor, finance, dates, MongoDB and identity. Apply them to all relevant changes.

## Implementation

- Apply SOLID, DRY, KISS, YAGNI and separation of concerns. Always design modular, reusable, easily changed units with high cohesion and low coupling. Prefer composition where simpler. Fail fast.
- Reuse existing code before adding anything. Prefer built-in .NET APIs. Avoid speculative abstractions and unnecessary dependencies. Respect conventions. Write code, identifiers and technical comments in English.
- Fix root causes with minimal, focused changes. Preserve unrelated behavior. Only clean up touched code within scope. Avoid unrelated renames, formatting and refactors. Check references before removing dead code. Leave no debug scaffolding or commented-out code.
- Never expose credentials or sensitive financial data in code, output or logs. Use synthetic data in development. Never test against production. Enforce authenticated ownership on all data operations.

## Verification

- Do not create a test project. Reproduce bugs before fixing where possible. Add repeatable manual regression scenarios for fixes and new rules, including edge cases. Keep any existing unit checks independent and deterministic.
- After code changes build, run relevant existing checks first, then broaden according to risk. Validate behavior. Never weaken checks, suppress failures or introduce unexplained warnings. For docs, verify links and content.
- Review git diff, new files and final status. Report actual results, failures and gaps. Never claim unverified success.

## Git and permissions

- NEVER commit automatically. Always ask for and receive explicit approval before EACH individual commit. Previous approval never carries over. If commits are forbidden, leave changes uncommitted.
- Require explicit authorization before staging, pushing, merging, rebasing, resetting, cleaning, stashing, switching or deleting branches, rewriting history, opening PRs, deploying or destructive data operations. Never discard user changes. Stage only scoped paths when authorized. Never mix unrelated changes. Suggest Conventional Commits when requested.

## Context and communication

- Search symbols first. Read only relevant sections beyond mandatory context. Avoid rereading unchanged files, generated output, dependencies, bin, obj and .git unless needed. Limit logs, use diffs and consult external sources only when needed. Never trade correctness, security or verification for token savings.
- Keep AGENTS.md and CONTEXTO.md compact. Update affected docs when behavior changes. Store details once in docs/ and link them. Record decisions and regression evidence where relevant.
- Reply in European Portuguese. Be direct. Avoid repeating requests, applied code, documented decisions, basic explanations, lengthy plans or unnecessary alternatives. Resolve low-risk details independently. Ask about consequential functional choices and required permissions. Distinguish completed from proposed work. Summarize changes, verification, risks and Git state proportionately.
