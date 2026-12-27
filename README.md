# AI Engineering Lab

[![hitl-send-reply](https://github.com/compilandoideas/ai-engineering-lab/actions/workflows/hitl-send-reply-ci.yml/badge.svg)](https://github.com/compilandoideas/ai-engineering-lab/actions/workflows/hitl-send-reply-ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Small, independent experiments in AI engineering. Each one is runnable, tested and documented,
with its design decisions, trade-offs and real execution evidence. No hype, no definitions:
code you can clone and run.

| Experiment | What it shows | Stack |
|---|---|---|
| [hitl-send-reply](experiments/hitl-send-reply/) | Selective human-in-the-loop for an agent tool: the LLM proposes, the application authorizes | C# · .NET 10 · Microsoft Agent Framework · ASP.NET Core · Blazor · xUnit |

## Open and run

There is no solution at the root: open the one of the experiment you want. Its first project is the
one to run, so F5 in Visual Studio (or the run button in Rider or VS Code with C# Dev Kit) starts it.

| Experiment | Open | Run | Needs |
|---|---|---|---|
| hitl-send-reply | `experiments/hitl-send-reply/HitlSendReply.slnx` | `HitlSendReply.AppHost` (or `dotnet run --project HitlSendReply.AppHost` from its folder) | .NET 10 SDK, Docker; a model key is optional |

Each experiment's README has the full steps: tests, a real model, evaluations.

## Conventions

- `experiments/<name>/` is self-contained: code, tests, README, data. It has its own solution, its
  own package versions (`Directory.Packages.props`) and its own CI workflow filtered by its folder,
  so one experiment can change versions or stack without touching another.
- The first project in an experiment's solution is the one to run.
- Nothing shared as code at the root: no root `Directory.Build.props` or `Directory.Packages.props`.
  What experiments have in common is written here.
- Fictional data and simulated providers by default; a real model is optional and configurable.
  Keys go in user secrets or the environment, never in the repo.
- Results in a README come from a run that produced a file in the repo, or they are not there.

## License

[MIT](LICENSE): use it, copy it, change it.
