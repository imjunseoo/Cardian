using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 1장 「출근」의 진행 규칙(순수 C#): 누구에게 말을 걸면 어떤 대사가 나오는가.
    /// 대사 문구는 Docs/STORY/04_ch1_script.md → Resources/Story/ch1.json, 여기서는 id만 고른다.
    /// </summary>
    public static class Ch1
    {
        public const string MoaMet = "ch1_moa_met", MoaStamped = "ch1_moa_stamped", MoaAlt = "ch1_moa_alt";
        public const string DowinMet = "ch1_dowin_met", DowinSent = "ch1_dowin_sent";
        public const string Ended = "ch1_ended";

        public sealed class Talk
        {
            public readonly List<string> Lines = new List<string>();
            /// <summary>대사가 끝난 뒤 일어나는 일: "report"(의뢰 보고 + 1장 끝 장면), "dowin_run"(도윈이 숲 문으로 감), 없으면 null.</summary>
            public string Event;

            public Talk Add(string prefix, int from, int to)
            {
                for (int i = from; i <= to; i++) Lines.Add(prefix + i);
                return this;
            }
        }

        /// <summary>도윈은 수락 뒤 리에트가 망을 보라고 시키면 숲 문으로 옮겨 간다.</summary>
        public static bool DowinAtGate(GameState s) => s.Has(DowinSent);

        /// <summary>수락 전에는 숲 문을 못 나간다("의뢰서 없이 가면 공짜 노동이야").</summary>
        public static bool GateOpen(GameState s) => s.Quest == null || s.Quest.Stage != QuestStage.Offered;

        public static string BlankLine(int blankCards) => blankCards >= 1 && blankCards <= 3 ? "ch1_blank_" + blankCards : null;

        static bool Once(GameState s, string flag) => s.Flags.Add(flag);

        public static Talk TalkTo(string npc, GameState s)
        {
            var t = new Talk();
            var stage = s.Quest != null ? s.Quest.Stage : QuestStage.Reported;
            switch (npc)
            {
                case "moa":
                    if (stage == QuestStage.Offered)
                    {
                        if (Once(s, MoaMet)) t.Add("ch1_moa_before_", 1, 3); else t.Lines.Add("ch1_moa_before_r1");
                    }
                    else if (stage == QuestStage.Active)
                    {
                        if (Once(s, MoaStamped)) t.Add("ch1_moa_accept_", 1, 4);
                        else if (Once(s, MoaAlt)) t.Lines.Add("ch1_moa_active_r1");
                        else { s.Flags.Remove(MoaAlt); t.Lines.Add("ch1_moa_active_r2"); } // 번갈아
                    }
                    else if (stage == QuestStage.Done)
                    {
                        t.Add("ch1_moa_done_", 1, 4).Add("ch1_end_", 1, 6);
                        t.Event = "report";
                    }
                    else t.Lines.Add("ch1_moa_after_r1");
                    break;

                case "dowin":
                    if (stage == QuestStage.Offered)
                    {
                        if (Once(s, DowinMet)) t.Add("ch1_dowin_before_", 1, 2); else t.Lines.Add("ch1_dowin_before_r1");
                    }
                    else if (stage == QuestStage.Active)
                    {
                        if (Once(s, DowinSent)) { t.Add("ch1_dowin_accept_", 1, 5); t.Lines.Add("ch1_deck_hint"); t.Event = "dowin_run"; }
                        else if (s.Quest.Count >= 1) t.Add("ch1_dowin_active_r", 2, 3);
                        else t.Lines.Add("ch1_dowin_active_r1");
                    }
                    else if (stage == QuestStage.Done) t.Add("ch1_dowin_done_", 1, 2);
                    else t.Lines.Add("ch1_dowin_after_r1");
                    break;

                case "torben":
                    t.Lines.Add(stage == QuestStage.Offered ? "ch1_torben_before_1" : stage == QuestStage.Active ? "ch1_torben_active_1" : "ch1_torben_done_1");
                    break;

                case "mina":
                    if (stage == QuestStage.Offered) t.Add("ch1_mina_before_", 1, 2);
                    else if (stage == QuestStage.Reported) t.Lines.Add("ch1_mina_after_1");
                    else t.Lines.Add("ch1_mina_active_1");
                    break;
            }
            return t;
        }
    }
}
