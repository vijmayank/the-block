# The Block — Project Memory

## Execution Approach

We use **subagent-driven execution** for implementation.

- One subagent per task from the implementation plan
- **Do not proceed to the next phase until the current phase passes human evaluation**
- After each phase is complete, stop and wait for explicit human approval before starting the next phase

## Key Documents

- **Design spec:** `docs/superpowers/specs/2026-06-28-vehicle-auction-design.md`
- **Architecture decisions:** `docs/adr/ADR-001-fullstack-architecture.md`
- **Implementation plan:** `docs/superpowers/plans/2026-06-28-vehicle-auction-implementation.md`
- **E2E test guide:** `docs/superpowers/plans/2026-06-28-vehicle-auction-e2e-tests.md`

## Project Summary

OPENLANE take-home challenge — buyer side of a vehicle auction platform.

**Stack:** React 18 + Vite + TypeScript + Tailwind + shadcn/ui (frontend) · ASP.NET Core 8 + EF Core + SQLite + SignalR (backend) · Claude Haiku for AI bot bidding

**Phases:**
1. Backend foundation (models, seed, vehicles API)
2. Bidding API (persist bids, validation)
3. SignalR real-time (hub + smoke test)
4. Frontend inventory page
5. Vehicle detail page + bidding UI
6. Claude Haiku bot bidding

## API Keys (both optional)

- `UNSPLASH_ACCESS_KEY` — real car photos; falls back to `placehold.co` URLs from `data/vehicles.json`
- `ANTHROPIC_API_KEY` — AI bot bidding; app works fully without it (bots simply don't appear)
