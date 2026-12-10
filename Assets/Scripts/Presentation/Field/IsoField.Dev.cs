namespace Cardian
{
    /// <summary>개발자 도구(DevTools)가 필드에 시키는 일(12-09). 정식 흐름과 같은 길(StartRunWith · ChooseArtifactThen · PickCards)을 쓴다.</summary>
    public sealed partial class IsoField
    {
        public bool DevInTower => _tower && Run != null;

        /// <summary>분위기·그림자 다시 입히기(미리보기 층 · 그림자 배율을 바꾼 뒤).</summary>
        public void DevRefreshLook()
        {
            if (_view == null) return;
            UnityEngine.UI.RawImage v = _view;
            Look.Apply(v, _tower && Run != null ? Look.ForFloor(Run.Floor) : Look.Now);
            if (_tower && Run != null) SetVoid(Look.VoidFor(Look.ForceFloor > 0 ? Look.ForceFloor : Run.Floor));
        }

        /// <summary>새 판을 그 층에서(11층이면 짝돌 채비까지 정식대로).</summary>
        public void DevStartRun(int floor) => StartRunWith(floor, null);

        public void DevPickArtifact()
        {
            if (!DevInTower || _towerUi == null || _busy) return;
            DevHold();
            ChooseArtifactThen(Artifacts.Offer(Run.Rng, Run.Floor, true), () => _busy = false);
        }

        public void DevPickCard()
        {
            if (!DevInTower || _towerUi == null || _busy) return;
            DevHold();
            Run.CardPicks++;
            PickCards(() => _busy = false);
        }

        /// <summary>고르기 창을 띄우기 전: 갈래 카드를 닫고 다 고를 때까지 갈래를 안 띄움.</summary>
        void DevHold()
        {
            _busy = true;
            StopPath();
            _towerUi.ClosePaths();
            PreviewPath(null, false);
        }

        /// <summary>층 표시·HUD 다시(조건·HP를 바꾼 뒤).</summary>
        public void DevRefresh()
        {
            if (_hud == null) return; // 아직 다 안 지어진 필드(층을 막 옮긴 직후)
            RefreshHud();
            if (DevInTower) RefreshFloorLabel();
        }
    }
}
