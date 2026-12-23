# Start here

Use [README](README.md) and [operations](docs/OPERATIONS.md) to launch this existing application. See [acceptance](docs/ACCEPTANCE.md) for verification, [learning guide](docs/LEARNING_GUIDE.md) for study and [handoff](HANDOFF.md) for continuity.

## Historical starter instructions

The original planning prompts below are archived. Do not initialize a new project or credentials on the existing machine.
# SupportAI — start here

1. Extract this package into a new dedicated SupportAI folder on your laptop. If you already have a repo, compare and merge documentation rather than overwriting existing files.
2. Open the folder in Codex (local project). It should find root AGENTS.md. Keep this folder as the shared project root in VS Code/Visual Studio when code exists.
3. Copy the initial prompt below into Codex. Review its preflight and approve only the next milestone. Do not hand over passwords or API keys in chat.
4. After the local n8n instance is available, follow docs/LOCAL_SETUP.md to connect MCP. If you prefer connecting your existing n8n Cloud now, follow the same MCP steps with the copied Cloud server URL, but do not expose your local API publicly and do not modify classroom workflows. Local-first is recommended for complete integration.
5. Keep all specifications, workflow exports (sanitized), and progress in the repository. At each new session ask Codex to read AGENTS.md and PROGRESS.md first.

## First prompt — paste into Codex

You are my senior full-stack and Agentic AI engineering partner for SupportAI. I am a Computer Engineering graduate familiar with .NET and Angular. I have Codex, Docker Desktop, Visual Studio and VS Code on my Windows laptop. I want to build this as a professional portfolio project and understand the agentic architecture, not just receive generated code.

Read AGENTS.md, PLANS.md, PROGRESS.md and every document under docs/. They are the project specification and constraints. Do not assume the application already exists. Begin M0 only: inspect this workspace and installed environment using read-only commands (dotnet --info, node --version, npm --version, git --version, docker version, docker compose version, available ports, n8n MCP configuration/connectivity where available). Do not print secrets. Verify supported compatible versions against official documentation. Propose local-first Docker architecture with n8n, Qdrant, SQL Server, and development email sink if appropriate. Note that n8n Cloud cannot directly call my laptop's localhost API. Tell me what is installed, what is missing, which credentials I must configure manually, your recommended folder layout, version choices, and the smallest next milestone with acceptance tests. If MCP is connected, discover capabilities read-only; do not edit any external workflow. Do not install, scaffold, publish, commit, push, or deploy yet. Stop after the preflight with a concrete M1 plan for my approval.

## Later prompt — after approval

Read AGENTS.md, PLANS.md, PROGRESS.md and docs/. Implement only the approved milestone M[number] following its acceptance criteria and the last agreed decisions. Keep the diff focused; ask before external writes or destructive actions. Run relevant build/tests and record actual evidence, sanitized workflow exports when applicable, and any blockers. Explain agentic design decisions and stop for my review before starting another milestone.

