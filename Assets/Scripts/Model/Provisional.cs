using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 임시 글: 대본(Docs/STORY/04_ch1_script.md → ch1.json)에 아직 없는 id를 물었을 때만 쓴다.
    /// 스토리 세션이 같은 id로 글을 쓰면 그쪽이 먼저다. 여기 글은 자리 채우기일 뿐 정본이 아니다.
    /// </summary>
    public static class Provisional
    {
        public sealed class Line
        {
            public readonly string Who;
            public readonly string[] T;
            public Line(string who, params string[] t) { Who = who; T = t; }
        }

        const string R = "리에트", Tb = "토르벤", Mi = "미나", St = "노점 주인";

        static readonly Dictionary<string, Line> Lines = new Dictionary<string, Line>
        {
            // 첫 장면: 꿈 → 깨어남
            { "ch1_dream_1", new Line(null, "붉은 잎이 지고 있다.") },
            { "ch1_dream_2", new Line(null, "누군가 등을 돌린 채 서 있다. 낡은 코트.") },
            { "ch1_dream_3", new Line(null, "\"세 장을 지켜라.\"") },
            { "ch1_dream_4", new Line(null, "무슨 뜻이냐고 물으려는데, 목소리가 나오지 않는다.") },
            { "ch1_dream_5", new Line(null, "\"……출근만 해라.\"") },
            { "ch1_wake_1", new Line(R, "……또 그 꿈.") },
            { "ch1_wake_2", new Line(R, "해가 벌써 저기까지. 지각이다.") },
            { "ch1_wake_3", new Line(R, "출근하자.") },
            { "ch1_area_home", new Line(null, "리에트의 집") },

            // 의뢰서 · 목표
            { "ch1_sheet_1", new Line(null, "시작의 숲. 목격 세 곳: 벌목 자리, 연못가, 돌다리 앞.") },
            { "ch1_sheet_2", new Line(null, "이끼 고블린 무리. 퇴치 바람.") },
            { "ch1_sheet_3", new Line(null, "") },
            { "ch1_goal_1", new Line(null, "목격 지점: 벌목 자리") },
            { "ch1_goal_2", new Line(null, "목격 지점: 연못가") },
            { "ch1_goal_3", new Line(null, "목격 지점: 돌다리 앞") },

            // 곁가지: 토르벤
            { "sq_torben_offer_1", new Line(Tb, "용병 양반, 숲에 가는 길이지?") },
            { "sq_torben_offer_2", new Line(Tb, "벌목 자리 수레 옆에 연장 상자를 두고 왔어.", "고블린 때문에 나무꾼들이 통 못 가.") },
            { "sq_torben_offer_3", new Line(R, "가는 길이니까요. 수당은 따로 받을게요.") },
            { "sq_torben_active_1", new Line(Tb, "연장 상자는 벌목 자리 수레 옆이야.") },
            { "sq_torben_pick_1", new Line(R, "연장 상자. 생각보다 무겁다.") },
            { "sq_torben_done_1", new Line(Tb, "이거야, 이거. 고맙네.") },
            { "sq_torben_done_2", new Line(Tb, "삯이랑, 창고에 남는 선반 하나 가져가.") },
            { "sq_torben_after_1", new Line(Tb, "선반은 쓸 만한가?") },
            { "sq_torben_goal", new Line(null, "토르벤: 벌목 자리의 연장 상자") },
            { "sq_torben_goal_return", new Line(null, "토르벤에게 연장 상자 전하기") },
            { "sq_torben_note_done", new Line(null, "은화 12닢과 선반을 받았다") },

            // 곁가지: 미나
            { "sq_mina_offer_1", new Line(Mi, "숲에 가? 그럼 버섯 좀 따다 줘.") },
            { "sq_mina_offer_2", new Line(Mi, "길가에 반짝이는 것 세 송이면 돼. 저녁 국에 넣게.") },
            { "sq_mina_offer_3", new Line(R, "……일이 늘어나네.") },
            { "sq_mina_active_1", new Line(Mi, "버섯은 아직이야? 급한 건 아니야.") },
            { "sq_mina_pick_1", new Line(R, "버섯. 먹어도 되는 거겠지.") },
            { "sq_mina_done_1", new Line(Mi, "어머, 실한 것만 골랐네.") },
            { "sq_mina_done_2", new Line(Mi, "응급약 한 병이랑, 안 쓰는 깔개 줄게. 집에 깔아.") },
            { "sq_mina_goal", new Line(null, "미나: 숲 버섯 {n}/3") },
            { "sq_mina_goal_return", new Line(null, "버섯을 미나에게") },
            { "sq_mina_note_done", new Line(null, "응급약 카드와 깔개를 받았다") },
            { "sq_note_accept", new Line(null, "곁가지 의뢰를 맡았다") },

            // 전투 안내(대본 9절이 먼저다. 여기는 대본이 빠졌을 때만)
            { "tut_b1_plan_1", new Line(null, "손패의 카드를 칸 세 개에 놓는다.", "다 놓았으면 [개시] (Space).") },
            { "tut_b1_enemy_1", new Line(null, "적은 세 칸 가운데 한 칸을 노린다.", "노린 칸에 패링 카드가 있으면 경합.") },
            { "tut_clash_1", new Line(null, "뜨는 순서대로 W·A·S·D를 누른다.", "시간 안에 전부 맞혀야 한다.") },
            { "tut_b2_plan_1", new Line(null, "적을 눌러 칠 대상을 고른다.", "공격은 고른 적에게 간다.") },
            { "tut_b3_plan_1", new Line(null, "적이 많으면 맞는 횟수도 많다.", "약한 적부터 쓰러뜨려 수를 줄이자.") },
            { "ch1_battle_hint", new Line("리에트", "아팠던 데를 또 쳐.") },
            { "ch1_battle_banner_many", new Line(null, "이끼 고블린 무리가 길을 막는다!") },
            { "tut_b1_habit_1", new Line(null, "이끼 고블린은 자기가 마지막으로 맞은 칸을", "다음 턴에 그대로 노린다.") },
            { "tut_b1_habit_2", new Line(null, "칸 위에 뜬 표식이 그 칸이다.", "거기에 패링을 놓으면 경합이 열린다.") },

            // 가게
            { "shop_mina_hello_1", new Line(Mi, "필요한 거 있으면 봐.") },
            { "shop_stall_hello_1", new Line(St, "어서 와요. 집에 들일 만한 건 다 있어요.") },
            { "shop_stall_hello_2", new Line(St, "산 건 집에서 F를 누르면 놓을 수 있어요.") },
            { "ch1_stall_1", new Line(St, "오늘은 뭘 들여 갈래요?") },
            { "ch1_stall_name", new Line(null, "노점 주인") },
            { "shop_buy_ok", new Line(null, "샀다") },
            { "shop_no_silver", new Line(null, "은화가 모자라다") },

            // 숲의 쉬는 곳
            { "ch1_rest_campfire", new Line(R, "누가 피워 둔 불이지. 잠깐만 쬐고 가자.") },
            { "ch1_note_rest", new Line(null, "한숨 돌렸다. HP가 가득 찼다") },

            // 집
            { "home_look_door", new Line(null, "문패: 리에트.") },
            { "home_bed_1", new Line(R, "조금만 눕자. ……조금만.") },
            { "home_bed_note", new Line(null, "푹 쉬었다. 체력이 가득 찼다.") },
            { "home_decor_hint", new Line(null, "F: 집 꾸미기") },
        };

        public static Line Get(string id) => id != null && Lines.TryGetValue(id, out var l) ? l : null;
    }
}
