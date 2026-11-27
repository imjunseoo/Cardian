using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cardian.Tests
{
    /// <summary>2장 길 안내: 단계마다 가리키는 자리가 그 지도에 실제로 있고, 그 상태에서 보이는가(11-27 "게시판까지 길안내가 작동 안 함").</summary>
    public class Ch2GuideTests
    {
        [System.Serializable] sealed class F { public IsoField.MapObject[] objects; }

        static GameState AfterCh1()
        {
            var s = new GameState();
            s.Quest.Accept(); for (int i = 0; i < 3; i++) s.Quest.Progress(); s.ReportQuest();
            s.Flags.Add(Ch1.Ended);
            return s;
        }

        static void AssertExists(Ch1.Waypoint wp, GameState s, string step)
        {
            Assert.IsNotNull(wp, step);
            if (wp.Kind == "furn") return; // 집 가구는 지도 파일이 아니라 진행 상태(집 꾸미기)에 있다
            var file = Resources.Load<TextAsset>("Maps/" + wp.Map + "_objects");
            Assert.IsNotNull(file, step + ": 지도 " + wp.Map);
            var objs = JsonUtility.FromJson<F>(file.text).objects;
            bool found = false;
            foreach (var o in objs)
                if (o.kind == wp.Kind && (wp.Id == null || o.id == wp.Id) && IsoField.When(o.when, s)) found = true;
            Assert.IsTrue(found, $"{step}: {wp.Map}에 {wp.Kind}:{wp.Id}가 없거나 이 상태에서 안 보임");
        }

        [Test]
        public void EveryMainStep_PointsAtSomethingThere()
        {
            var s = AfterCh1();
            Ch2.StartChapter(s);
            AssertExists(Ch2.MainWaypoint(s), s, "Afternoon");
            s.Flags.Add(Ch2.GurukMet);
            AssertExists(Ch2.MainWaypoint(s), s, "Sleep");
            Ch2.Sleep(s);
            Assert.AreEqual(Ch2.Step.Board, Ch2.StepOf(s));
            AssertExists(Ch2.MainWaypoint(s), s, "Board(의뢰서 보기 전)");
            s.Flags.Add(Ch2.SheetSeen);
            AssertExists(Ch2.MainWaypoint(s), s, "Board(모아에게)");
            Ch2.Accept(s);
            AssertExists(Ch2.MainWaypoint(s), s, "Search");
        }

        [Test]
        public void EverySideStep_PointsAtSomethingThere()
        {
            var s = AfterCh1();
            Ch2.StartChapter(s); s.Flags.Add(Ch2.GurukMet); Ch2.Sleep(s);
            foreach (var q in new List<string>(Ch2.BoardSides(s))) Ch2.TakeSide(s, q);
            Ch2.TakeSide(s, Ch2.Guruk);
            foreach (var q in Ch2.Sides)
            {
                if (!Ch2.SideActive(s, q)) continue;
                if (q != Ch2.Mill) AssertExists(Ch2.SideWaypoint(s, q), s, q + " 할 일");
                s.Flags.Add(Ch2.Met(q));
                AssertExists(Ch2.SideWaypoint(s, q), s, q + " 보고");
            }
        }
    }
}
