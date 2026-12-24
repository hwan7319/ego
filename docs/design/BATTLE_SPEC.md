# EGO — Battle Specification

**Status:** Sprint 0.5 approved design. The [numbered decision record](../../notebook/06_Sprint0_5_Decisions.md) provides the detailed rules and owner-supplied Workshop 59–60 context. The Phase 1 implementation contract below describes the repository prototype separately.

## 1. Intent
- **Confirmed:** Unity mobile turn-based collectible RPG in a Korean Three Kingdoms setting.
- **Confirmed:** Player preparation, individual hero build choices and **skill interactions** are central; team synergies supplement, rather than replace, hero identity.
- **Confirmed:** All hero rarities should have reasons to be used. Avoid forcing one optimal deck.
- **Confirmed:** Battle is automated by default; pre-battle planning matters.

## 2. Combat participants and EGO
- **Confirmed:** Standard combat is 6v6. Player formations have six heroes. PvE opposition can field one to six heroes, with rarity composition defined per stage.
- **Confirmed:** EGO supports from outside the formation. At most one core and two support auras may be equipped; all slots are optional.
- **Confirmed:** Acquiring a distinct hero unlocks its unique aura, whether or not that hero is fielded.
- **Confirmed:** Aura bonuses can respond to the count of heroes by nation and troop type. Exact numbers are **provisional**.
- **Conflict requiring documentation reconciliation:** `docs/11_EGO.md` says EGO occupies one of the six battle slots. Preserve that historical file for now; the newer decision governs new battle code.
- **Confirmed:** Unique auras have their full effect when unlocked and have no separate upgrades. One copy of a unique aura may be equipped across the loadout. Both slot types grant the base effect; core adds its exclusive effect.
- **Confirmed:** Effects define activation conditions and recipients separately. Nation/troop counts come from entry formation and remain fixed through deaths and revivals. Sum percentage bonuses by stat, cap where configured, apply once to the pre-aura stat, then add flat bonuses. PvE enemies use the same slot limits and calculations when their stage grants auras; show them before battle.
- **Deferred:** numeric effects, threshold counts and enabled per-stat caps.

## 3. Formation and builds
- **Confirmed:** Base rarities are B, A, S, SR and SSR. A full player formation needs at least one A/B hero and at most three SSR heroes. Tutorial loan heroes fill compliant formations. PvE enemy rarities are stage-defined. Validate player composition before entering battle.
- **Confirmed:** Hero branch choice determines role/build and may alter skill set, stats, AI stance and equipment preset.
- **Confirmed:** Branch switches occur before battle, not mid-battle; each branch stores its own allocation/skill-tree/AI/equipment choices.
- **Confirmed:** Same named hero is owned once; duplicates become upgrade resources (exact conversion deferred).
- **Confirmed:** SSR and SR heroes have three branches; S, A and B heroes have two. Unlock one default branch on acquisition and remaining branches through hero progression.
- **Deferred:** exact branch unlock conditions, progression values and equipment effects.

## 4. Turn model
- **Confirmed:** Maximum **10 rounds**.
- **Confirmed:** Each living hero has **one normal/base action per round**.
- **Confirmed:** Speed determines **action order only**; it does not grant additional base actions.
- **Confirmed:** Specific skills may grant extra actions; these must use a bounded event/action system.
- **Confirmed:** Establish a seeded tie order at entry and retain it for the battle. Apply speed changes immediately to heroes with a remaining base action opportunity. A revived hero with an unused opportunity re-enters by current speed; see decision 113 for revival during its own turn start.
- **Confirmed:** Actions are chosen by auto AI; offensive, defensive and balanced stances are configurable before battle and can default from active branch.
- **Confirmed:** Up to five preset rules are evaluated in order. Execute the first eligible rule, scoring its valid targets. If none is executable, score basic attacks and usable active skills. Apply skill-specific target filters and resolve score ties by seed. Reactions are separate. Skip rules referencing unequipped skills; those rules still count toward the limit.
- **Confirmed:** After the current action and reactions, execute extra actions in acquisition order, appending chained actions at the tail. Consume the per-hero round allowance at registration. Death cancels pending extra actions; incapacitation at execution skips the action. Neither restores allowance.
- **Confirmed:** Reactions are ordered by skill priority, speed and seeded order. Apply the per-initiating-action limit; retain completed effects and log skipped reactions at the limit.
- **Confirmed:** Initial skill prototype uses cooldowns; a later stage introduces ultimate energy. A cooldown of N blocks the next N base opportunities. Record eligibility before the regular turn-start decrement. Explicit reduction to zero before selection can unlock use in that action. Extra actions do not decrement regularly.
- **Deferred:** AI scoring details, reaction priorities and limits, cooldown values and energy quantities.

## 5. Damage, status and interaction
- **Confirmed:** One unified defense statistic with ratio-based mitigation; skill-specific penetration and damage modifiers can be layered.
- **Confirmed formula:** `damage = rawDamage * K / (K + Defense)`. Apply percentage penetration, then flat penetration, and floor effective defense at zero. `K` remains unapproved.
- **Current prototype only:** `DamageCalculator` uses integer `K = 1000`, no penetration, minimum 1 damage. This is not a finalized balance formula.
- **Confirmed:** Hit chance is base hit chance plus attacker accuracy minus target evasion. Critical chance is attacker critical chance minus target critical resistance. Probability bounds, base hit chance and critical damage multiplier remain open.
- **Confirmed:** Bleed/burn/poison use limited stacks; DoT ticks at the **affected hero's turn start**, with durations tracked per stack.
- **Provisional:** an illustrative stack cap of three was discussed, **not finalized**.
- **Confirmed:** Status chance is base skill chance plus effect accuracy minus target effect resistance; guaranteed applications bypass the roll. Bounds remain open.
- **Confirmed:** At basic turn start record cooldown eligibility and decrement before DoT. Tick existing stacks in application order, completing each tick's reactions before the next, then decrement each ticked stack. Newly applied stacks first tick and decrement at the target's next basic turn start. At cap replace shortest remaining duration, then lowest remaining total damage, then earliest application.
- **Confirmed:** General buffs/debuffs obey both group and effect caps; replacement policy is group-defined. Decrement at the target's base turn end. Extra actions do not process these regular ticks/decrements. Death removes buffs/debuffs and preserves energy and cooldowns; revive HP is skill-defined.
- **Confirmed:** Skill interaction should be event-driven and generic (e.g., react to bleed/counter events), not hard-coded named-hero pairings.
- **Deferred:** numeric reaction budget, status chance bounds, stack caps and effect-specific balance.

## 6. Battle end and fast battle
- **Confirmed:** Check terminal conditions after the current action and relevant reactions. Both sides eliminated is a draw. Before the round-10 timeout, process eligible queued extra actions within their limits; stop the queue on a terminal result.
- **Confirmed:** Standard timeout compares surviving hero count, then remaining HP divided by entry maximum HP for the whole six-hero team, then draw. Dead heroes contribute zero current HP. PvE with different starting counts uses the stage victory objective. For boss defeat, all designated bosses must remain down after reactions and at least one player hero must survive; escorts may remain. A surviving boss at timeout means defeat. In survival stages, early enemy elimination with a surviving ally grants immediate victory.
- **Confirmed:** Three-star stage completion unlocks fast battle that **runs the same simulation without animations**, not a reward-only sweep.
- **Confirmed:** Clear grants one star. Two stage-defined conditions must both be met in a single clear to earn three stars and unlock fast battle. Each fast-battle request creates a fresh snapshot from the current loadout and runs once. Entry costs and repeat reward rules match normal battle; use the actual result of that run.
- **Deferred:** stage-specific conditions, reward values and UI.

## 7. Implementation contract for Phase 1

The current basic-attack prototype still uses 6v6 cardinality, formation/team/ID speed ties, raw remaining HP after survivor count at timeout, immediate defeat checks, and the provisional damage constant. These are current implementation details. Approved design changes above require a separate implementation task.
1. Input: validated six-hero snapshots per team and a deterministic seed.
2. Run: create fresh runtime hero state, sort turns, select one target, calculate base damage, emit events.
3. Output: battle result, round count, final HP and ordered event log.
4. No EGO aura calculation, branch UI, equipment, skills or statuses in Phase 1; preserve extensibility.
5. **Never mutate persistent owned hero data during a battle.**
6. Execute EditMode tests and a Unity scene smoke test before calling the prototype playable.

## 8. Traceability / missing source material
- The repository's individual `notebook/05_Meeting_Log/Sprint0_Workshop*.md` files currently end at Workshop 35.
- Workshops 36–56: **original transcripts unavailable in this repository**. Recent conversational summaries establish some decisions above, but not exact historical wording, numbering, formula constants or exceptions. Do not invent them.
- Workshop 57: recent explicit decisions cover branch equipment presets, confirmation before taking equipped gear, and a pure C# battle engine separated from Unity.
- Workshop 58: Phase 1 implementation approved on a dedicated feature branch, with `main` unchanged.
- Workshop 59–60: owner-supplied summaries and subsequent approvals are captured in the Sprint 0.5 decision record. The separate .NET 8 prototype and its reported tests are not part of this repository's Phase 1 verification.
- Before balancing or finalizing unresolved details, obtain original workshop records or fresh owner confirmation.

## 9. References
- `docs/00_PROJECT.md`
- `docs/05_BATTLE.md`
- `docs/06_HERO_SYSTEM.md`
- `docs/11_EGO.md`
- `notebook/06_Decisions.md`
- `unity/README_PHASE1.md`
- [Sprint 0.5 decisions 01–120](../../notebook/06_Sprint0_5_Decisions.md)

## 10. Narrative boundary for stage design

**Confirmed (120):** Major historical outcomes remain fixed in the main story. Player choice may change the path through events, relationships and outcomes within historical gaps. Choices that change major historical outcomes are allowed in separate alternate-history content.
