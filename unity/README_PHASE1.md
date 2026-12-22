# EGO — Workshop 58 Phase 1 (prototype)

Branch: `feature/battle-prototype-phase1`. The default branch is not modified.

## Scope
- 6 vs 6, automatic basic attacks, speed ordering, at most 10 rounds.
- Immutable battle setup snapshot and per-battle runtime HP.
- Seeded deterministic target selection and event log.
- Temporary damage formula and temporary 10-round timeout tiebreaker, **not approved Workshop 56 values**.
- No auras, skills, DoT, equipment or synergy calculations in Phase 1.

## Unity setup
1. Open the `unity/` folder with Unity 6 (target 6000.0.40f1; use an installed compatible version if necessary).
2. Create a new empty scene locally.
3. Add a GameObject and attach `EGO.Presentation.BattlePrototypeController`.
4. Enter Play mode; click **Start Battle**. A debug IMGUI log is displayed.
5. Run EditMode tests from the Unity Test Runner. The tests have **not been run in CI**.

## Architecture and next steps
`Assets/_EGO/Scripts/Core/BattleEngine.cs` is pure C# without Unity dependencies.
`Assets/_EGO/Scripts/Presentation` contains the Unity-specific adapter.

**Before balance work:** reconcile Workshop 56-1 defense formula, Workshop 56-3 speed rules, Workshop 56-4 defense structure against the original workshop decisions. The damage formula and timeout tie breaker in this commit are provisional. Add Unity scene asset, assembly definitions and more rigorous test coverage after validating Unity editor imports.

No existing design documents have been edited.
