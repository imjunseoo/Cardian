using System.IO;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 자동 저장 1칸: <저장 폴더>/save1.json (GameState.ToData를 JSON으로).
    /// 저장 폴더 = 실행 인자 -cdSaveDir "경로" 또는 Application.persistentDataPath.
    /// 실행 인자 -cdNoSave면 읽지도 쓰지도 않는다(캡처·검증이 사용자의 실제 저장을 건드리지 않게).
    /// </summary>
    public static class SaveSystem
    {
        public static bool Enabled => !DebugAutomation.Flag("-cdNoSave");

        static string Dir => DebugAutomation.Arg("-cdSaveDir") ?? Application.persistentDataPath;
        public static string FilePath => Path.Combine(Dir, "save1.json");

        public static bool Exists => Enabled && File.Exists(FilePath);

        public static GameState Load()
        {
            if (!Exists) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return GameState.FromData(d);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Save] 불러오기 실패 → 새로 시작: " + e.Message);
                return null;
            }
        }

        public static void Save(GameState s)
        {
            if (!Enabled || s == null) return;
            try
            {
                Directory.CreateDirectory(Dir);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(s.ToData(), true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath); // 쓰다 끊겨도 이전 저장이 깨지지 않게 임시 파일을 거친다
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Save] 저장 실패: " + e.Message);
            }
        }

        public static void Delete()
        {
            if (Enabled && File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
