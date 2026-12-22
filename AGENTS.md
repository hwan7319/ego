# EGO — Repository Agent Instructions

> Scope: repository-wide. Applies to Codex and other coding agents working in this checkout.
> Authority: working agreement recorded during Sprint 0.5; do not infer missing historical workshop content.

## Mission
Build EGO, a Unity-based Korean Three Kingdoms collectible turn-based RPG, in which player choice, hero builds and skill interactions matter. Keep the game maintainable, deterministic where possible, and testable without a running Unity scene.

## Read before changing battle code
1. `docs/design/BATTLE_SPEC.md` — current battle rules and explicit unresolved points.
2. `docs/design/DATA_ARCHITECTURE.md` — persistent/master/runtime data boundaries.
3. `docs/00_PROJECT.md`, `docs/05_BATTLE.md`, `docs/06_HERO_SYSTEM.md`, `docs/11_EGO.md` — existing project philosophy and historical context.
4. `notebook/06_Decisions.md` and `notebook/05_Meeting_Log/` — decisions and original workshop records **where present**.
5. `unity/README_PHASE1.md` — current prototype limitations.

## Source of truth and conflicts
- Explicit recent user-approved decisions take precedence over older contradictory documents; **record the conflict and request clarification** when a decision cannot be verified.
- Current battle agreement: **six fielded heroes per side; EGO outside the six-slot formation, providing auras**. `docs/11_EGO.md` still describes EGO occupying one of six slots; that passage is historical and needs a separately approved reconciliation.
- The repository only contains individual workshop files through Workshop 35 at the time this guide was written. Do not fabricate Workshop 36–58 transcripts or treat inferred summaries as verbatim records.
- Label each claim `Confirmed`, `Provisional`, `Unverified historical detail`, or `Proposed` as appropriate.
- Preserve older docs and meeting records until the owner separately authorizes revisions.

## Engineering boundaries
- Pure C# battle domain: no `UnityEngine`, `MonoBehaviour`, UI or animation dependencies.
- Unity presentation is an adapter consuming battle events/state; no damage or turn rules in views.
- Distinguish static definitions, persistent owned data, immutable battle-entry snapshots, and mutable runtime state.
- One base action per living hero per round; speed orders turns, not action count. Extra actions require explicit skills and bounded processing.
- Seed random choices; make event logs reproducible and unit-test core rules.
- Battle-entry data must not mutate the player's persistent hero/equipment inventory.
- Resolve equipment preset ownership conflicts **before battle**, with explicit confirmation before transferring an item equipped by another hero.
- Do not silently lock in balance constants, cooldowns, rarity quotas, or timeout scoring where still provisional.
- Write focused EditMode tests for every rule change. Never claim tests passed without executing them.

## Git and safety
- For the current sprint, work **only** on `feature/battle-prototype-phase1`; do not modify `main`.
- No merge, force push, publication, or unrelated refactors without owner approval.
- Avoid overwriting pre-existing design documents unless separately authorized.
- Summarize changed paths, decisions, unverified assumptions, tests actually run, and remaining risks after each implementation task.
- If local Unity Editor is unavailable, state that compile/runtime validation remains unverified.

## Current priority
Sprint 0.5: documentation alignment. Sprint 1: make Phase 1 6v6 auto battle actually import, compile and run in Unity; then expand skills/statuses/auras in later phases.
