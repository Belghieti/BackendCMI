@AGENTS.md

# Claude-specific notes
- House workflow skills to load for backend work: `dev` (vault → graph → `backend-dev` agent → verify → `/save`),
  `devops` (build once / promote many; confirm host + container before any action), `graphify` (graph before grep).
- Substantive answers go to the user as an Artifact page plus a short chat orientation; finished `.md`
  deliverables are opened in VS Code (`code <file>`). Keep chat short — the user reads pages, not scrollback.
- Never print secrets. `appsettings.json` and `NuGet.Config` contain committed credentials — read them when a
  script needs a connection, never echo them, redact as `<REDACTED>` in any note or vault entry.
- Commit and push only when explicitly asked. Never touch `release/v1.0.4` (frozen).
- Every data script in `etc/docker/*.sh` previews by default; run `APPLY=1` only after showing the preview.
- Session memory lives in the Claude project memory dir; long-term project history goes to the vault
  (`~/second-brain/projects/CMIBills-Backend/`). Prior vault decisions are binding unless the user overrides them.
