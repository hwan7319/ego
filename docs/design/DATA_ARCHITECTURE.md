# EGO — Hero and Battle Data Architecture

**Status:** Workshop 57 approved architecture + Sprint 0.5 proposed schema outline.  
**Caution:** Class names and field layouts below are implementation **proposals**, not proof that all fields were formally approved or already exist in code.

## 1. Architectural decision
**Confirmed (Workshop 57-3, option B):** pure C# battle engine independent of Unity's scene, animation and UI layers. Unity controllers/adapters render and control playback of battle events.

```text
Unity UI / BattleController
          |
          v
BattleEntryAssembler (validates, resolves gear, snapshots)
          |
          v
Pure C# BattleEngine
  - TurnScheduler
  - ActionResolver
  - DamageCalculator
  - StatusEffectSystem (later)
  - CombatEventDispatcher (later)
  - BattleResultEvaluator
          |
          v
BattleResult + ordered CombatEvents
          |
          v
Unity presentation / fast simulation / automated tests
```

## 2. Data ownership boundaries

| Layer | Suggested types | Ownership and mutability |
|---|---|---|
| Static master data | `HeroDefinition`, `BranchDefinition`, `SkillDefinition`, `EquipmentDefinition`, `AuraDefinition` | Authoring definitions; ScriptableObject is suitable in Unity, converted to plain data for core logic |
| Persistent player data | `OwnedHeroData`, `BranchBuildData`, `OwnedEquipment`, `UnlockedAuraData` | Saved and updated by inventory/progression systems **outside** battle |
| Battle-entry snapshot | `HeroBattleSnapshot`, `BattleSetup`, `AuraLoadoutSnapshot` | Detached, validated, **immutable** inputs to a battle |
| Battle runtime | `BattleHero`, `BattleState`, `StatusEffectInstance`, cooldowns, energy | Mutable within a single battle only |
| Battle output | `CombatEvent`, `BattleResult` | Ordered replay/debug records and final outcome |

## 3. Hero ownership and branch builds
**Confirmed:** A player's named hero has one owned instance. Duplicates convert into upgrade resources. Exact duplicate currency rules remain unverified.

Suggested persistent shape:

```text
OwnedHeroData
  instanceId
  heroId
  level / stars / awakening (growth rules deferred)
  activeBranchId
  branchBuilds[branchId] -> BranchBuildData
    allocatedStats
    selectedSkillNodes
    aiStance
    equipmentPreset[slot] -> equipmentInstanceId
```

- **Confirmed (Workshop 57-1, B):** equipment presets are saved per branch and applied when switching branch.
- **Confirmed:** Equipment inventory is shared; saving a preset reference does **not** duplicate the equipment instance.
- **Confirmed (Workshop 57-2, C):** if activating a preset would take an item **currently equipped by another hero**, show a confirmation **before** transferring ownership. Never silently strip gear.
- **Confirmed:** Resolve branch and equipment conflicts **before battle**; battle snapshots remain fixed until completion.
- **Unresolved:** exact slot types, equipment uniqueness constraints, save migration strategy, and UI copy.

## 4. Snapshot boundary
Proposed `HeroBattleSnapshot` contains:
- owned hero instance ID, master hero ID, selected branch ID, team, formation position
- calculated combat stats (HP, attack, defense, speed; crit/accuracy/evasion when implemented)
- resolved skill IDs/parameters and selected AI stance
- resolved equipment instance IDs and derived bonuses
- validated aura/synergy effects supplied separately or precomputed at battle entry

**Invariant:** battle runtime never writes back HP, cooldowns, statuses, or temporary modifiers to `OwnedHeroData`. Long-term rewards are applied through a separate post-battle transaction.

## 5. Runtime state and event contract
Suggested runtime fields:
- current HP, energy, cooldowns, status instances, acted-this-round flag
- actor/team/position, stable ID, skill state and bounded reaction budget (later)

Suggested event fields:
- sequence number, round, event type, actor ID, target ID, value, source skill/status, optional metadata
- deterministic order suitable for replay, fast battle and debugging

**Confirmed:** seeded deterministic simulation is the intended engineering direction. Exact PRNG/serialization/replay compatibility across versions is not yet specified.

## 6. Current implementation mapping (Phase 1)
- `unity/Assets/_EGO/Scripts/Core/BattleEngine.cs` contains `HeroSetup`, `BattleHero`, `BattleEngine`, `BattleEvent`, `BattleResult`, `DamageCalculator`.
- `unity/Assets/_EGO/Scripts/Presentation/BattlePrototypeController.cs` is a Unity IMGUI debugging adapter.
- `unity/Assets/_EGO/Tests/EditMode/BattleEngineTests.cs` provides initial NUnit test cases.
- These are **early scaffolding**, not the full Workshop 57 data model. Unity compilation and tests have not yet been independently verified.
- Phase 1 has no persistent save/inventory layer, branch preset switcher, aura calculation or runtime skill/status engine.

## 7. Suggested incremental migration (not yet approved code changes)
1. Keep Phase 1 `BattleEngine` compiling; test deterministic round ordering and results.
2. Split types into files only when useful; do not create abstractions without use.
3. Add a snapshot assembler separate from battle engine; feed plain C# immutable battle input.
4. Implement branch build storage and pre-battle equipment conflict confirmation in the progression layer.
5. Add generic skills/status event hooks with explicit reaction limits.
6. Add aura loadout calculation and fast battle using the same engine.

## 8. Unverified history and open decisions
- The repository contains workshop transcript files only through Workshop 35. Do not recreate Workshop 36–56 from assumptions.
- Exact hero rarity tiers and branch counts (SSR 3 / lower rarity 2 were examples), growth formulas, equipment slot rules, skill tree node costs, status stack cap and timeout tie breaker require confirmation.
- The newer EGO-as-outside-aura-support decision conflicts with `docs/11_EGO.md`; do not rewrite that document without separate approval.
- Numerical examples and class layouts are not balance approvals.
