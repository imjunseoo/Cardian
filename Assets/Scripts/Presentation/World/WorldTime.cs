using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 월드 전용 시간 배율(FX_LOG 1-18b 슬로우모션): 캐릭터 애니·월드 이펙트·코드가 움직이는 돌에만 곱한다.
    /// UI·경합 타이머·입력은 실제 시간 그대로. Frozen = 히트스톱(11-27 사용자 "게임 주스"): 이펙트까지 월드 전체가 한 박자 멈춘다.
    /// </summary>
    public static class WorldTime
    {
        public static float Scale = 1f;
        public static bool Frozen;
        public static float Eff => Frozen ? 0f : Scale;
        public static float Dt => Time.deltaTime * Eff;
    }
}
