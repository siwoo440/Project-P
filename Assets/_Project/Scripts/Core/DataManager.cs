using System;
using ProjectP.Data;
using UnityEngine;

namespace ProjectP.Core
{
    /// <summary>
    /// StaticData(읽기 전용 게임 정의 데이터)의 소유자. CLAUDE.md 2장
    /// 런타임에 데이터를 수정하는 기능을 두지 않는다.
    /// </summary>
    public class DataManager : MonoBehaviour
    {
        public GameDatabase Database { get; private set; }

        public void Initialize(GameDatabase database)
        {
            if (database == null)
            {
                throw new InvalidOperationException(
                    "GameDatabase가 연결되지 않았습니다. 00_Boot의 [Bootstrap] 오브젝트 인스펙터를 확인하세요.");
            }

            if (database.Puzzle == null || database.Gems.Count == 0)
            {
                throw new InvalidOperationException(
                    "퍼즐 데이터(PuzzleConfig·GemData)가 GameDatabase에 없습니다. 메뉴 Project P > Build All을 실행하세요.");
            }

            database.ValidateCharacterRoster(); // 시작 16명과 스킬·패시브 원본 참조 검사
            database.ValidateEnemyCatalog(); // 적 기본 수치와 행동 원본 참조 검사
            Database = database;
        }
    }
}
