using System.Collections.Generic;
using System.Text;
using EGO.Battle;
using UnityEngine;

namespace EGO.Presentation
{
    // Attach to any GameObject in an empty scene and press Play.
    // Minimal IMGUI debug interface; replace with proper Unity UI after engine validation.
    public sealed class BattlePrototypeController : MonoBehaviour
    {
        private string report = "Press Start Battle.";
        private int seed = 12345;

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20, 20, Mathf.Min(750, Screen.width - 40), Screen.height - 40), GUI.skin.box);
            GUILayout.Label("EGO | Phase 1 | 6v6 Auto Battle");
            GUILayout.Label("Seed: " + seed);
            if (GUILayout.Button("Start Battle")) StartBattle();
            if (GUILayout.Button("Next Seed")) seed++;
            GUILayout.TextArea(report, GUILayout.ExpandHeight(true));
            GUILayout.EndArea();
        }

        private void StartBattle()
        {
            var setups = new List<HeroSetup>();
            for (int i = 0; i < 6; i++)
            {
                setups.Add(new HeroSetup { Id = "Ally_" + i, Team = Team.Ally, Position = i,
                    MaxHp = 200, Attack = 35 + i * 2, Defense = 15, Speed = 20 + i });
                setups.Add(new HeroSetup { Id = "Enemy_" + i, Team = Team.Enemy, Position = i,
                    MaxHp = 200, Attack = 32 + i * 2, Defense = 15, Speed = 20 + i });
            }
            var result = new BattleEngine().Run(setups, (uint)seed);
            var builder = new StringBuilder();
            builder.AppendLine("Result: " + result.Outcome + " / Rounds: " + result.RoundsPlayed);
            foreach (var hero in result.Heroes)
                builder.AppendLine(hero.Id + " HP " + hero.Hp + "/" + hero.MaxHp);
            builder.AppendLine("--- Event log ---");
            foreach (var evt in result.Events) builder.AppendLine(evt.ToString());
            report = builder.ToString();
            Debug.Log(report);
        }
    }
}
