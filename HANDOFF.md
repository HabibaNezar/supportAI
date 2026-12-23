# SupportAI handoff

Read docs/ACCEPTANCE.md, docs/EVALUATION.md, docs/OPERATIONS.md and PROGRESS.md. The local app is ready for a supervised portfolio demo. Full acceptance remains conditional. Preserve the original SQL catalog, .env, project User Secrets and Docker volumes. No commit or push. All project files were originally untracked.

## Latest checkpoint

- Angular 4200 and background API 5080 left running. Check /health/ready first. Stop only the recorded background API via scripts/Stop-Api.ps1. Startup instructions in README.
- Five workflows published via local OAuth MCP. Chat uses the 1455-character prompt, five iterations and unchanged deadlines. Baseline, intermediate and final datasets are in docs/evaluation-results.csv, evaluation-stabilized.csv and evaluation-acceptance.csv. Use a new -Run name for future tests.
- Backend 12 unit and 10 integration passed, six UI tests passed, production builds and Edge --complete passed. All local security and recovery details are in the acceptance report.
- Same-host recovery artifacts retained under ignored .local/SupportAIProof29aa57ce and .local/supportaiprobeb8444f18 and corresponding stopped LocalDB and Compose resources. Do not reset these or the live environment.
- Next investigate upstream latency with provider-side sanitized request timing and quota evidence. Final timeouts on label and trace followed successful search callbacks. Do not infer a 429 or increase timeouts from these observations. Verify hosted CI and clean-machine recovery separately if authorized.
