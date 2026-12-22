# EGO — Battle Specification

**Status:** Sprint 0.5 consolidated working specification (2026-12-22).  
**Sources:** recent owner-approved Workshop 57/58 decisions and accessible discussion context; existing repository docs for philosophy. **Not a reconstruction of missing meeting transcripts.**

## 1. Intent
- **Confirmed:** Unity mobile turn-based collectible RPG in a Korean Three Kingdoms setting.
- **Confirmed:** Player preparation, individual hero build choices and **skill interactions** are central; team synergies supplement, rather than replace, hero identity.
- **Confirmed:** All hero rarities should have reasons to be used. Avoid forcing one optimal deck.
- **Confirmed:** Battle is automated by default; pre-battle planning matters.

## 2. Combat participants and EGO
- **Confirmed (newer decision):** Six fielded heroes vs six fielded heroes.
- **Confirmed (newer decision):** EGO is the player identity and supports from **outside** the six hero slots, using **one core aura plus two support auras**.
- **Confirmed:** Acquiring a distinct hero unlocks its unique aura, whether or not that hero is fielded.
- **Confirmed:** Aura bonuses can respond to the count of heroes by nation and troop type. Exact numbers are **provisional**.
- **Conflict requiring documentation reconciliation:** `docs/11_EGO.md` says EGO occupies one of the six battle slots. Preserve that historical file for now; the newer decision governs new battle code.
- **Deferred:** detailed aura stacking, progression, and exact numeric effects.

## 3. Formation and builds
- **Confirmed as recent working rule:** No more than three SSR heroes; include at least one A/B rarity hero in a full formation.
- **Unresolved:** exact rarity naming and tutorial/under-six exceptions. Do not hard-code the restriction into Phase 1's battle engine without a validated roster schema and exceptions.
- **Confirmed:** Hero branch choice determines role/build and may alter skill set, stats, AI stance and equipment preset.
- **Confirmed:** Branch switches occur before battle, not mid-battle; each branch stores its own allocation/skill-tree/AI/equipment choices.
- **Confirmed:** Same named hero is owned once; duplicates become upgrade resources (exact conversion deferred).
- **Deferred:** branch unlock tables, rarity-dependent counts, progression values, and equipment effects.

## 4. Turn model
- **Confirmed:** Maximum **10 rounds**.
- **Confirmed:** Each living hero has **one normal/base action per round**.
- **Confirmed:** Speed determines **action order only**; it does not grant additional base actions.
- **Confirmed:** Specific skills may grant extra actions; these must use a bounded event/action system.
- **Working implementation rule:** deterministic ties by formation position then team and stable ID. The precise tie policy has **not been independently verified against the missing workshop originals**.
- **Confirmed:** Actions are chosen by auto AI; offensive, defensive and balanced stances are configurable before battle and can default from active branch.
- **Deferred:** complete utility AI scoring, cooldown/energy costs, action priorities and target selection.

## 5. Damage, status and interaction
- **Confirmed:** One unified defense statistic with ratio-based mitigation; skill-specific penetration and damage modifiers can be layered.
- **Working formula:** `damage = rawDamage * K / (K + Defense)`; `K` is a **tunable, unapproved constant**.
- **Current prototype only:** `DamageCalculator` uses integer `K = 1000`, no penetration, minimum 1 damage. This is not a finalized balance formula.
- **Confirmed:** Crit, accuracy and evasion are separate mechanics; detailed formulas deferred.
- **Confirmed:** Bleed/burn/poison use limited stacks; DoT ticks at the **affected hero's turn start**, with durations tracked per stack.
- **Provisional:** an illustrative stack cap of three was discussed, **not finalized**.
- **Confirmed:** Status application normally considers chance/resistance; explicit skill conditions may guarantee an application.
- **Confirmed:** Skill interaction should be event-driven and generic (e.g., react to bleed/counter events), not hard-coded named-hero pairings.
- **Deferred:** loop prevention budget, reaction priority, status resist formulas, duration semantics, and stacking balance.

## 6. Battle end and fast battle
- **Confirmed:** End immediately when a team is defeated, or stop at the 10-round cap.
- **Unresolved:** exact timeout victory/draw scoring. **Current Phase 1 placeholder:** living hero count, then total remaining HP, then draw.
- **Confirmed:** Three-star stage completion unlocks fast battle that **runs the same simulation without animations**, not a reward-only sweep.
- **Deferred:** star criteria, rewards, stage restrictions and fast-battle UI.

## 7. Implementation contract for Phase 1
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
- Before balancing or finalizing unresolved details, obtain original workshop records or fresh owner confirmation.

## 9. References
- `docs/00_PROJECT.md`
- `docs/05_BATTLE.md`
- `docs/06_HERO_SYSTEM.md`
- `docs/11_EGO.md`
- `notebook/06_Decisions.md`
- `unity/README_PHASE1.md`
