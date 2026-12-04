using System; // 데이터 등록 오류 처리
using System.Collections.Generic;
using UnityEngine;

namespace ProjectP.Data
{
    /// <summary>
    /// StaticData 묶음. DataManager는 이 에셋 하나를 통해 모든 정의 데이터를 조회한다.
    /// Resources 폴더를 쓰지 않고 00_Boot의 Bootstrapper에 직접 연결한다.
    ///
    /// 캐릭터 정의가 소유한 스킬과 고유 패시브까지 같은 데이터베이스에서 조회한다.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Project P/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        private const int StartingCharacterCount = 16; // 기획서의 시작 보유 캐릭터 수
        [SerializeField] private PuzzleConfig puzzleConfig;
        [SerializeField] private List<GemData> gems = new List<GemData>();
        [SerializeField] private List<CharacterData> characters = new List<CharacterData>(); // 전체 캐릭터 목록

        public PuzzleConfig Puzzle => puzzleConfig;
        public IReadOnlyList<GemData> Gems => gems;
        public IReadOnlyList<CharacterData> Characters => characters; // 캐릭터 정의 읽기 전용 목록

        /// <summary>종류에 해당하는 보석 정의. 없으면 null.</summary>
        public GemData GetGem(GemType type)
        {
            foreach (var gem in gems)
            {
                if (gem != null && gem.Type == type) return gem;
            }

            return null;
        }

        public CharacterData GetCharacter(string id) // 식별자로 캐릭터 정의 조회
        { // 캐릭터 조회 시작
            if (string.IsNullOrWhiteSpace(id)) return null; // 잘못된 캐릭터 ID 거부
            foreach (var character in characters) // 등록된 캐릭터 조회
            { // 등록 캐릭터 비교 시작
                if (character != null && character.Id == id) return character; // 동일 ID의 에셋 반환
            } // 등록 캐릭터 비교 끝

            return null; // 등록되지 않은 캐릭터
        } // 캐릭터 조회 끝

        public void ValidateCharacterRoster() // Boot에서 캐릭터 참조와 고유 ID 검사
        { // 캐릭터 목록 검증 시작
            var idSet = new HashSet<string>(StringComparer.Ordinal); // 캐릭터 ID 중복 검사
            var skillSet = new HashSet<string>(StringComparer.Ordinal); // 스킬 ID 중복 검사
            var passiveSet = new HashSet<string>(StringComparer.Ordinal); // 패시브 ID 중복 검사
            var starters = 0; // 시작 보유 인원수
            foreach (var character in characters) // 등록 에셋 전체 검사
            { // 등록 캐릭터 검사 시작
                if (character == null || string.IsNullOrWhiteSpace(character.Id) || !idSet.Add(character.Id)) // 빠진 에셋과 ID 중복 확인
                { // 잘못된 캐릭터 등록
                    throw new InvalidOperationException("GameDatabase의 캐릭터 참조 또는 ID가 누락되거나 중복됐습니다."); // Boot 중단 사유
                } // 잘못된 캐릭터 처리 끝

                if (character.BaseStats.MaxHp <= 0 || character.DefaultSkill == null || character.Passive == null || // 전투에 필요한 기본 정의 확인
                    string.IsNullOrWhiteSpace(character.Passive.Id) || !passiveSet.Add(character.Passive.Id)) // 패시브 고유 ID 확인
                { // 필수 정의 누락 처리
                    throw new InvalidOperationException($"{character.Id}의 체력, 대표 스킬 또는 고유 패시브를 확인하세요."); // 잘못된 캐릭터 ID 안내
                } // 필수 정의 처리 끝

                var prefix = $"SKILL_{character.Id}_"; // 스킬 소유자 ID 접두부
                foreach (var skill in character.Skills) // 캐릭터가 소유한 스킬 참조 검사
                { // 소유 스킬 검사 시작
                    if (skill == null || string.IsNullOrWhiteSpace(skill.Id) || // 스킬 참조와 ID 누락 검사
                        !skill.Id.StartsWith(prefix, StringComparison.Ordinal) || !skillSet.Add(skill.Id)) // 소유자와 전체 고유 ID 검사
                    { // 잘못된 스킬 등록 처리
                        throw new InvalidOperationException($"{character.Id}에 소유하지 않은 스킬 또는 중복·누락된 스킬이 있습니다."); // 잘못된 스킬 소유 관계 안내
                    } // 잘못된 스킬 등록 처리 끝
                } // 소유 스킬 검사 끝

                if (character.StartsUnlocked) starters++; // 시작 보유 캐릭터 집계
            } // 등록 캐릭터 검사 끝

            if (starters != StartingCharacterCount) // 시작 인원수 확인
            { // 시작 인원 누락 처리
                throw new InvalidOperationException($"시작 보유 캐릭터는 {StartingCharacterCount}명이어야 합니다. 현재 {starters}명입니다."); // 실제 등록 인원 안내
            } // 시작 인원 누락 처리 끝
        } // 캐릭터 목록 검증 끝
    }
}
