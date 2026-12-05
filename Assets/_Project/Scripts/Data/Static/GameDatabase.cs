using System; // 데이터 등록 오류 처리
using System.Collections.Generic;
using System.Linq; // 페이즈 행동 목록의 일괄 검사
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
        [SerializeField] private List<EnemyData> enemies = new List<EnemyData>(); // 적 정의와 행동 패턴 목록
        [SerializeField] private List<StageData> stages = new List<StageData>(); // 챕터별 스테이지 정의 목록
        [SerializeField] private List<PlanetData> planets = new List<PlanetData>(); // 선택 순서로 등록한 독립 행성 목록
        [SerializeField] private List<RewardData> rewards = new List<RewardData>(); // 방과 스테이지에서 참조할 보상표
        [SerializeField] private List<EventData> events = new List<EventData>(); // 사건 방에서 사용할 선택지 원본
        [SerializeField] private List<StoryData> stories = new List<StoryData>(); // 스토리 방의 장면 원본
        [SerializeField] private GameAudioCues audioCues; // 정식 게임의 상황별 효과음 원본
        [SerializeField] private List<UiTextEntry> uiTexts = new List<UiTextEntry>(); // 설정과 안내에 쓰는 한국어 문구

        public PuzzleConfig Puzzle => puzzleConfig;
        public IReadOnlyList<GemData> Gems => gems;
        public IReadOnlyList<CharacterData> Characters => characters; // 캐릭터 정의 읽기 전용 목록
        public IReadOnlyList<EnemyData> Enemies => enemies; // 적 정의 읽기 전용 목록
        public IReadOnlyList<StageData> Stages => stages; // 기존 캠페인의 스테이지 정의 목록
        public IReadOnlyList<PlanetData> Planets => planets; // 행성 선택과 스테이지 탐색용 카탈로그
        public GameAudioCues AudioCues => audioCues; // Boot에서 연결할 효과음 에셋들
        public string GetUiText(string key) => uiTexts.Find(item => item != null && item.key == key)?.text ?? key; // 문구 작성 전에 키로 누락 위치 확인

        public EventData GetEvent(string id) => string.IsNullOrWhiteSpace(id) ? null : events.Find(item => item != null && item.Id == id); // 해당 방의 실제 이벤트 원본
        public StoryData GetStory(string id) => string.IsNullOrWhiteSpace(id) ? null : stories.Find(item => item != null && item.Id == id); // 해당 방의 실제 스토리 원본

        public StageData GetStage(string id) // 세션의 스테이지 식별자로 생성 규칙 읽기
        { // 스테이지 정의 검색 시작
            if (string.IsNullOrWhiteSpace(id)) return null; // 빈 스테이지 식별자 제외
            foreach (var stage in stages) // 등록된 스테이지 원본 검색
            { // 스테이지 식별자 비교 시작
                if (stage != null && stage.Id == id) return stage; // 같은 스테이지 정의 반환
            } // 스테이지 식별자 비교 끝
            foreach (var planet in planets) // 등록된 각 행성의 스테이지 검색
            { // 행성 스테이지 검색 시작
                if (planet == null) continue; // 비어 있는 행성 슬롯 제외
                foreach (var stage in planet.Stages) // 이 행성의 정식 스테이지 순회
                { // 행성 스테이지 식별자 비교 시작
                    if (stage != null && stage.Id == id) return stage; // 일치하는 행성 스테이지 반환
                } // 행성 스테이지 식별자 비교 끝
            } // 행성 스테이지 검색 끝
            return null; // 등록되지 않은 스테이지
        } // 스테이지 정의 검색 끝

        public RewardData GetReward(string id) // 방과 스테이지의 보상 식별자 조회
        { // 보상 정의 검색 시작
            if (string.IsNullOrWhiteSpace(id)) return null; // 보상 에셋 식별자가 없는 경우 기본 수치 사용
            foreach (var reward in rewards) // 등록된 보상표 조회
            { // 식별자 일치 여부 확인 시작
                if (reward != null && reward.Id == id) return reward; // 일치하는 원본 보상표 반환
            } // 식별자 일치 여부 확인 끝
            return null; // 등록되지 않은 보상표
        } // 보상 정의 검색 끝

        public EnemyData GetEnemy(string id) // 적 식별자로 원본 정의 조회
        { // 적 조회 시작
            if (string.IsNullOrWhiteSpace(id)) return null; // 빈 식별자 거부
            foreach (var enemy in enemies) // 등록된 적 정의 순회
            { // 등록 적 비교 시작
                if (enemy != null && enemy.Id == id) return enemy; // 동일한 ID의 적 정의
            } // 등록 적 비교 끝

            return null; // 등록되지 않은 적
        } // 적 조회 끝

        public void ValidateEnemyCatalog() // Boot에서 적 정의와 행동을 검사
        { // 적 데이터 검증 시작
            if (enemies.Count == 0) throw new InvalidOperationException("GameDatabase에 적 데이터가 없습니다."); // 빈 카탈로그 오류
            var enemyIds = new HashSet<string>(StringComparer.Ordinal); // 적 ID 중복 검사
            var skills = new Dictionary<string, EnemySkillData>(StringComparer.Ordinal); // 행동 ID별 원본 참조 검사
            foreach (var enemy in enemies) // 등록된 적 정의 순회
            { // 적 정의 확인 시작
                if (enemy == null || string.IsNullOrWhiteSpace(enemy.Id) || !enemyIds.Add(enemy.Id)) // 적 참조와 고유 ID 확인
                { // 잘못된 적 등록
                    throw new InvalidOperationException("GameDatabase의 적 참조 또는 ID가 누락되거나 중복됐습니다."); // Boot 실패 사유
                } // 잘못된 적 등록 끝

                if (enemy.BaseStats.MaxHp < 1 || enemy.BaseActionCount < 1 || enemy.ActionPattern.Count == 0) // 전투에 필요한 최소 수치 확인
                { // 불완전한 적 정의 처리
                    throw new InvalidOperationException($"{enemy.Id}의 체력, 기본 행동 카운트 또는 행동 패턴을 확인하세요."); // 대상 적 ID 안내
                } // 불완전한 적 정의 처리 끝

                if (enemy.Boss != null && (enemy.Rank != EnemyRank.Boss || enemy.SecondPhasePattern.Count == 0 || enemy.Boss.SecondPhaseHpPercent is < 1 or > 99)) throw new InvalidOperationException($"{enemy.Id}의 페이즈 행동과 전환 체력을 확인하세요."); // 보스 전용 패턴의 전환 범위 검사
                foreach (var action in enemy.ActionPattern.Concat(enemy.SecondPhasePattern)) // 모든 페이즈에 등록한 행동 검사
                { // 행동 참조 확인 시작
                    if (action == null || !action.IsConfigured() || skills.TryGetValue(action.Id, out var other) && other != action) // 누락·미설정·서로 다른 에셋의 ID 중복 확인
                    { // 잘못된 행동 데이터 처리
                        throw new InvalidOperationException($"{enemy.Id}의 행동 데이터가 누락됐거나 스킬 ID가 중복됐습니다."); // 잘못된 패턴의 적 ID 안내
                    } // 잘못된 행동 처리 끝

                    skills[action.Id] = action; // 같은 행동 에셋을 반복하는 패턴 허용
                } // 행동 참조 확인 끝
            } // 적 정의 확인 끝
        } // 적 데이터 검증 끝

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

    [Serializable] // 에셋에 기록하는 한국어 문구
    public sealed class UiTextEntry // Text Key와 실제 표시 문자열의 연결
    { // 설정 텍스트 항목 시작
        public string key; // 화면에서 조회할 안정적인 키
        public string text; // 현재 제공하는 한국어 문자열
    } // 설정 텍스트 항목 끝
}
