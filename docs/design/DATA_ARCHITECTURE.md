# EGO — Hero and Battle Data Architecture

**Status:** Approved Workshop 57 architecture and Sprint 0.5 data rules. See the [numbered decision record](../../notebook/06_Sprint0_5_Decisions.md).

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
**Confirmed:** A player's named hero has one owned instance. Duplicates convert into shared growth materials usable by other heroes. Rarity-dependent amounts and permitted uses remain open.

Suggested persistent shape:

```text
OwnedHeroData
  instanceId
  heroId
  level / promotion (shared by branches; values deferred)
  activeBranchId
  branchBuilds[branchId]
    mastery / masteryRewardProgress
    lastUsedPresetId
    presets[presetId]
      allocatedStats
      selectedSkillNodes / equippedSkillIds
      equipmentReferences[slot] -> equipmentInstanceId
      aiStance / orderedAiRules
```

- **Confirmed:** One branch and one preset are active at a time. Each branch provides three presets by default, with more unlockable through gameplay. Branch/preset changes are free outside battle. Restore the last used preset when switching branches, or preset 1 on first use. Each preset independently allocates the same level-based stat budget.
- **Confirmed:** Equipment inventory is shared; saving a preset reference does **not** duplicate the equipment instance.
- **Confirmed:** Resolve each equipment collision by moving the item or leaving its slot empty for the current application. Apply the complete branch/preset and equipment transition atomically after confirmation. Cancel preserves current selection and actual equipment. Exclusion or moving an item preserves saved references. Missing inventory items are displayed and may be applied as empty slots or the application canceled.
- **Confirmed:** Resolve branch and equipment conflicts **before battle**; battle snapshots remain fixed until completion.
- **Unresolved:** exact slot types, equipment uniqueness constraints, save migration strategy, and UI copy.

### SP, skill trees and presets

- **Confirmed:** Each unlocked branch receives the full hero-level base SP budget and its own capped mastery bonus SP. A newly unlocked branch receives the current level budget immediately. Each preset may independently allocate the branch's full budget; only active allocations affect battle.
- **Confirmed:** Primary and secondary trees share the budget. The available budget and node costs prevent maxing every skill. Prerequisite sets can require all or any nodes, with minimum ranks per prerequisite. Mutually exclusive groups allow one invested node per preset. Normal skills use shared slots with optional per-type limits and one copy per skill.
- **Confirmed:** Hero signature is automatically equipped in a dedicated slot. Its common effect grows with hero level/promotion and its branch-specific addition activates with that branch. Active, passive and reaction signatures follow their type's execution rules.
- **Confirmed:** Free reset affects only the active preset. Partial node refunds preserve downstream nodes still eligible through another prerequisite path. Preview affected nodes and SP; switching mutually exclusive investments validates and applies as one change, or preserves prior state. Unequip only invalidated skills and keep their ordered AI references inactive until re-equipped; they still count toward the five-rule limit.

### Mastery progression

- **Confirmed:** Reserve persistent mastery for owned heroes in the entry snapshot, irrespective of survival or actual action. Award participation XP after normal completion, with less on defeat and none on voluntary abandonment. Temporary tutorial heroes do not accrue persistent mastery. Mastery progresses quickly early and more slowly later; its maximum coincides with the final bonus SP award.
- **Confirmed:** Participation XP has a lifetime cap per owned hero, branch, stage and difficulty, shared between normal and fast battle. Objective mastery uses its own eligibility and award limits; qualifying wins and losses, including fast battle, count after normal completion.
- **Confirmed:** Evaluate catch-up eligibility at battle entry using the account's prior clear of the same stage/difficulty and branch mastery below the configured threshold. First clears earn base XP. Apply the whole eligible bonus for that battle even if it crosses the threshold, bounded together with base XP by the remaining participation cap. Re-evaluate eligibility on the next entry.
- **Deferred:** XP curve, participation payouts and caps, catch-up threshold and bonus rate, challenge conditions, bonus SP cap and award thresholds, stat budgets, growth values and skill node costs.

## 4. Snapshot boundary
Proposed `HeroBattleSnapshot` contains:
- owned hero instance ID, master hero ID, selected branch ID, team, formation position
- calculated combat stats (HP, attack, defense, speed; crit/accuracy/evasion when implemented)
- resolved skill IDs/parameters, selected AI stance and ordered rules from the active preset
- resolved equipment instance IDs and derived bonuses
- validated aura/synergy effects resolved by entry formation, with activation fixed for this battle

**Invariant:** battle runtime never writes back HP, cooldowns, statuses, or temporary modifiers to `OwnedHeroData`. Long-term rewards, mastery, challenge progress and clear records are applied through a separate post-battle transaction. Fast battle also builds a fresh entry snapshot, and uses the same progress rules for a normally ended battle.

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
- Rarity tiers, branch counts and timeout policy now follow Sprint 0.5 decisions 01, 03, 32 and 40. Growth formulas, equipment slot rules, skill node costs and status stack caps still require confirmation.
- The newer EGO-as-outside-aura-support decision conflicts with `docs/11_EGO.md`; do not rewrite that document without separate approval.
- Numerical examples and class layouts are not balance approvals.
