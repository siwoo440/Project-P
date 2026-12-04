using System; // 캐릭터 정렬과 수치 범위 확인
using System.IO; // 대표 스킬 저장 실패 처리
using System.Linq; // 보유 캐릭터와 스킬 목록 구성
using ProjectP.Core; // 진행 저장과 카탈로그 접근
using ProjectP.Data; // 캐릭터 성장과 대표 스킬 정보
using TMPro; // 캐릭터·능력치 정보 문구
using UnityEngine; // 프리뷰와 패널 컴포넌트
using UnityEngine.UI; // 목록과 대표 스킬 조작

namespace ProjectP.MainHub // 메인 허브 캐릭터 화면
{ // 캐릭터 화면 영역 시작
    public sealed class CharacterPanel : MonoBehaviour // 보유 캐릭터 선택과 대표 스킬 관리
    { // 캐릭터 상세 화면 시작
        public const int PageSize = 16; // 한 화면의 캐릭터 목록 자리 수

        [SerializeField] private Button[] slots; // 보유 캐릭터 목록 버튼
        [SerializeField] private Button previousPage; // 목록의 이전 페이지
        [SerializeField] private Button nextPage; // 목록의 다음 페이지
        [SerializeField] private GameObject detail; // 선택한 캐릭터의 상세 화면
        [SerializeField] private Image preview; // 캐릭터 유형 프리뷰
        [SerializeField] private TMP_Text characterName; // 캐릭터 식별자와 유형
        [SerializeField] private TMP_Text growth; // 현재 레벨과 경험치
        [SerializeField] private TMP_Text stats; // 기본·현재·레벨당 능력치
        [SerializeField] private TMP_Text passive; // 발동 조건과 고유 패시브 효과
        [SerializeField] private TMP_Text skillInfo; // 선택한 보유 스킬 설명
        [SerializeField] private TMP_Text feedback; // 스킬 설정 결과
        [SerializeField] private Button previousSkill; // 앞쪽 보유 스킬
        [SerializeField] private Button nextSkill; // 다음 보유 스킬
        [SerializeField] private Button setSkill; // 대표 스킬로 설정

        private CharacterData[] owned = Array.Empty<CharacterData>(); // 현재 보유한 등록 캐릭터
        private SkillData[] skills = Array.Empty<SkillData>(); // 선택 캐릭터의 보유 스킬
        private TMP_Text[] slotLabels; // 슬롯마다 표시할 이름
        private TMP_Text setSkillLabel; // 대표 지정 여부 버튼 문구
        private int selected = -1; // 보유 목록에서 선택한 위치
        private int page; // 현재 목록 페이지
        private int skillIndex; // 상세 화면에서 보고 있는 보유 스킬

        private void Awake() // 직렬화된 화면 버튼 연결
        { // 캐릭터 화면 조작 연결 시작
            slotLabels = new TMP_Text[slots.Length]; // 목록 이름 라벨의 보관 공간
            for (var i = 0; i < slots.Length; i++) // 화면에 배치한 캐릭터 자리
            { // 슬롯 버튼 설정 시작
                var index = i; // 현재 화면에서 누른 자리
                slotLabels[i] = slots[i].GetComponentInChildren<TMP_Text>(true); // 버튼 안 캐릭터 식별자 라벨
                slots[i].onClick.AddListener(() => SelectCharacter(page * slots.Length + index)); // 페이지에 맞는 캐릭터 선택
            } // 슬롯 버튼 설정 끝
            previousPage.onClick.AddListener(() => SelectCharacter((page - 1) * slots.Length)); // 이전 페이지 첫 캐릭터
            nextPage.onClick.AddListener(() => SelectCharacter((page + 1) * slots.Length)); // 다음 페이지 첫 캐릭터
            previousSkill.onClick.AddListener(() => BrowseSkill(-1)); // 이전 보유 스킬 확인
            nextSkill.onClick.AddListener(() => BrowseSkill(1)); // 다음 보유 스킬 확인
            setSkillLabel = setSkill.GetComponentInChildren<TMP_Text>(true); // 대표 지정 버튼의 현재 상태 라벨
            setSkill.onClick.AddListener(SaveRepresentative); // 선택한 스킬의 대표 지정 요청
        } // 캐릭터 화면 조작 연결 끝

        private void OnEnable() // 다른 허브 패널에서 돌아왔을 때 최신 저장 반영
        { // 보유 목록 갱신 시작
            var selectedId = selected >= 0 ? owned[selected].Id : null; // 다시 표시할 기존 선택
            var save = GameServices.Save.Data; // 현재 영구 진행의 읽기 데이터
            owned = GameServices.Data.Database.Characters.Where(character => CharacterProfileService.IsOwned(save, character)) // 등록·보유 캐릭터만 표시
                .OrderBy(character => character.Id, StringComparer.Ordinal).ToArray(); // 데이터 식별자 순서의 목록
            selected = Array.FindIndex(owned, character => character.Id == selectedId); // 목록 변경 뒤의 기존 선택 위치
            if (owned.Length == 0) // 보유한 등록 캐릭터가 없는 저장 확인
            { // 빈 목록 표시 시작
                detail.SetActive(false); // 상세 데이터가 없는 화면 숨김
                RenderRoster(); // 비어 있는 버튼 자리 정리
                return; // 빈 목록에는 추가 정보 없음
            } // 빈 목록 표시 끝
            SelectCharacter(Math.Max(0, selected)); // 기존 선택 또는 처음 보유 캐릭터
        } // 보유 목록 갱신 끝

        private void RenderRoster() // 현재 페이지의 캐릭터 버튼과 선택 표시
        { // 캐릭터 목록 표시 시작
            var hasPages = owned.Length > slots.Length; // 한 화면보다 보유 캐릭터가 많은 경우
            previousPage.gameObject.SetActive(hasPages); // 단일 페이지에서 목록 이동 숨김
            nextPage.gameObject.SetActive(hasPages); // 필요한 경우에만 이동 버튼 표시
            previousPage.interactable = page > 0; // 첫 페이지 이전 이동 제한
            nextPage.interactable = (page + 1) * slots.Length < owned.Length; // 마지막 페이지 뒤 이동 제한
            for (var i = 0; i < slots.Length; i++) // 현재 페이지의 목록 자리 갱신
            { // 목록의 개별 자리 표시 시작
                var index = page * slots.Length + i; // 이 자리가 가리키는 캐릭터 위치
                var occupied = index < owned.Length; // 실제로 등록된 보유 캐릭터 존재 여부
                slots[i].gameObject.SetActive(occupied); // 빈 자리 숨김
                if (!occupied) continue; // 숨긴 자리의 정보 설정 생략
                slotLabels[i].text = owned[index].Id; // 현지화 키 대신 현재 카탈로그 식별자 표시
                slots[i].interactable = index != selected; // 선택 중인 캐릭터 표시와 중복 클릭 방지
            } // 목록의 개별 자리 표시 끝
        } // 캐릭터 목록 표시 끝

        private void SelectCharacter(int index) // 목록 버튼으로 한 캐릭터의 상세 조회
        { // 캐릭터 선택 시작
            if (index < 0 || index >= owned.Length) return; // 페이지와 슬롯의 조회 범위 확인
            selected = index; // 선택한 보유 캐릭터 위치
            page = index / slots.Length; // 선택을 포함한 목록 페이지
            RenderRoster(); // 목록에 현재 선택 표시
            var character = owned[index]; // 표시할 캐릭터 정의
            var progress = CharacterProfileService.FindProgress(GameServices.Save.Data, character.Id); // 현재 영구 성장 상태
            var type = ArchetypePreview(character.Archetype); // 유형별 문자와 프리뷰 보석
            characterName.text = character.Id + " · " + type.Label; // 이름과 유형 구분
            preview.sprite = GameServices.Data.Database.GetGem(type.Gem)?.Icon; // 등록된 유형별 프리뷰 로드
            preview.enabled = preview.sprite != null; // 없는 아이콘의 기본 사각형 숨김
            ShowStats(character, progress); // 기본 능력치와 공식 성장 수치 표시
            passive.text = DescribePassive(character.Passive); // 고유 패시브 발동과 효과 표시
            skills = character.Skills.Where(skill => skill != null).ToArray(); // 이 캐릭터의 보유 기술만 제공
            skillIndex = Math.Max(0, Array.IndexOf(skills, CharacterProfileService.RepresentativeSkill(character, progress))); // 현재 대표 스킬부터 조회
            ShowSkill(progress); // 스킬 효과와 대표 지정 여부 표시
            feedback.text = string.Empty; // 다른 선택의 결과 메시지 초기화
            detail.SetActive(true); // 정보가 있는 캐릭터 상세 표시
        } // 캐릭터 선택 끝

        private void ShowStats(CharacterData character, CharacterProgress progress) // 레벨·경험치와 기본 능력치 5종
        { // 성장·능력치 요약 시작
            growth.text = FormatExperience(progress); // 캐릭터와 성장 화면의 경험치 표시 공유
            stats.text = FormatStats(character, progress); // 육성 레벨을 반영한 다섯 능력치
        } // 성장·능력치 요약 끝

        internal static string FormatExperience(CharacterProgress progress) // 캐릭터와 성장 화면의 경험치 문구
        { // 레벨 정보 출력 시작
            var level = Math.Clamp(progress?.level ?? 1, 1, CharacterStats.MaxLevel); // 유효한 표시 레벨
            return level == CharacterStats.MaxLevel ? $"Lv. {level} · 최대 레벨" // 만렙 상태에서 다음 레벨 요구량 숨김
                : $"Lv. {level}   EXP {Math.Max(0, progress?.exp ?? 0)} / {CharacterExperience.RequiredForNext(level)}"; // 현재 경험치와 다음 레벨 요구량
        } // 레벨 정보 출력 끝

        internal static string FormatStats(CharacterData character, CharacterProgress progress) // 캐릭터와 성장 화면의 능력치 문구
        { // 기본과 성장 능력치 계산 시작
            var level = Math.Clamp(progress?.level ?? 1, 1, CharacterStats.MaxLevel); // 실제 능력치 계산에 쓰는 레벨
            var start = character.BaseStats; // 레벨 1 시점 기본 능력치
            var step = character.GrowthPerLevel; // 레벨마다 증가하는 수치
            var now = start.AtLevel(step, level); // 현재 레벨 기준 능력치
            return "기본  /  현재  /  레벨당\n" // 세 가지 수치의 읽는 순서
                + $"최대 체력   {start.MaxHp}  /  {now.MaxHp}  /  +{step.MaxHp}\n" // 최대 체력 성장
                + $"물리 공격   {start.PhysicalAttack}  /  {now.PhysicalAttack}  /  +{step.PhysicalAttack}\n" // 물리 공격 성장
                + $"마법 공격   {start.MagicAttack}  /  {now.MagicAttack}  /  +{step.MagicAttack}\n" // 마법 공격 성장
                + $"방어력      {start.Defense}  /  {now.Defense}  /  +{step.Defense}\n" // 방어력 성장
                + $"저항력      {start.Resistance}  /  {now.Resistance}  /  +{step.Resistance}"; // 저항력 성장
        } // 기본과 성장 능력치 계산 끝

        private void BrowseSkill(int direction) // 보유 스킬 사이의 상세 정보 이동
        { // 스킬 표시 이동 시작
            var index = skillIndex + direction; // 다음으로 확인할 스킬 위치
            if (index < 0 || index >= skills.Length) return; // 보유 목록 밖으로 이동 제한
            skillIndex = index; // 현재 확인할 스킬 선택
            ShowSkill(CharacterProfileService.FindProgress(GameServices.Save.Data, owned[selected].Id)); // 실제 저장의 대표 지정 상태 갱신
            feedback.text = string.Empty; // 다른 스킬의 설정 결과 지우기
        } // 스킬 표시 이동 끝

        private void ShowSkill(CharacterProgress progress) // 현재 보유 스킬과 대표 지정 상태 표시
        { // 스킬 정보 표시 시작
            var skill = skills.Length > 0 ? skills[skillIndex] : null; // 현재 확인하는 보유 스킬
            var active = skill != null && CharacterProfileService.RepresentativeSkill(owned[selected], progress) == skill; // 선택 스킬의 기존 대표 지정 확인
            var skillLevel = skill != null ? CharacterProfileService.SkillLevel(progress, skill.Id) : 1; // 저장의 강화 레벨
            skillInfo.text = skill == null ? "보유 스킬 없음" // 유효한 기술 목록이 없는 경우
                : $"{skill.Id} · Lv. {skillLevel}\n{skill.EffectPreviewName} · 재사용 {skill.Cooldown}턴"; // 보유 스킬의 실제 효과와 기본 쿨타임
            previousSkill.gameObject.SetActive(skills.Length > 1); // 기술이 1개일 때 탐색 생략
            nextSkill.gameObject.SetActive(skills.Length > 1); // 다중 기술에만 탐색 버튼 표시
            previousSkill.interactable = skillIndex > 0; // 첫 보유 스킬 이전 이동 방지
            nextSkill.interactable = skillIndex + 1 < skills.Length; // 마지막 스킬 이후 이동 방지
            setSkillLabel.text = active ? "대표 스킬 지정됨" : "대표로 지정"; // 현재 대표 지정 상태의 문구
            setSkill.interactable = skill != null && progress != null && !active; // 변경 가능한 경우에만 설정 허용
        } // 스킬 정보 표시 끝

        private void SaveRepresentative() // 전용 서비스로 검증하고 저장 성공 후 표시 변경
        { // 대표 지정 저장 시작
            if (!setSkill.interactable) return; // 변경할 수 없는 요청 차단
            var save = GameServices.Save; // 영구 진행 저장 서비스
            var candidate = save.CopyForUpdate(); // 원본과 분리한 변경 후보
            var character = owned[selected]; // 변경을 요청한 보유 캐릭터
            if (!CharacterProfileService.TrySetRepresentative(candidate, character, skills[skillIndex].Id)) return; // 보유 스킬과 이전 선택 검증
            try // 검증한 대표 스킬을 디스크에 확정
            { // 후보 저장 시작
                save.Commit(candidate); // 쓰기 성공 이후 현재 진행 반영
            } // 후보 저장 끝
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) // 저장 파일 접근 오류 처리
            { // 저장 실패 안내 시작
                Debug.LogWarning(exception.Message); // 저장 실패 원인 기록
                feedback.text = "대표 스킬을 저장하지 못했습니다."; // 변경 실패에 대한 화면 피드백
                return; // 이전 진행과 대표 지정 표시 유지
            } // 저장 실패 안내 끝
            ShowSkill(CharacterProfileService.FindProgress(save.Data, character.Id)); // 확정된 대표 스킬 화면 갱신
            feedback.text = "대표 스킬을 변경했습니다."; // 다음 편성에 적용될 변경 확인
        } // 대표 지정 저장 끝

        private static (string Label, GemType Gem) ArchetypePreview(CharacterArchetype type) => type switch // 프로토타입 유형별 이미지 대응
        { // 유형 표시 목록 시작
            CharacterArchetype.Physical => ("물리 공격형", GemType.Physical), // 물리형 프리뷰와 역할
            CharacterArchetype.Magic => ("마법 공격형", GemType.Magic), // 마법형 프리뷰와 역할
            CharacterArchetype.Survival => ("생존형", GemType.Heal), // 생존형 프리뷰와 역할
            _ => ("보드 제어형", GemType.Chaos) // 보드 제어형 프리뷰와 역할
        }; // 유형 표시 목록 끝

        internal static string DescribePassive(PassiveData data) // 캐릭터와 편성 화면의 고유 패시브 요약
        { // 패시브 상세 표시 시작
            if (data == null) return "고유 패시브 없음"; // 패시브 정의가 없는 경우
            var trigger = data.Trigger == PassiveTrigger.BattleStart ? "전투 시작" : "패시브 편성 중"; // 발동 조건 표시
            var effect = data.EffectKind switch // 게임 규칙에 맞는 효과 이름과 단위
            { // 패시브 효과 이름 시작
                PassiveEffectKind.PhysicalAttackPercent => $"물리 공격 +{data.Amount:P0}", // 물리 공격 보정
                PassiveEffectKind.MagicAttackPercent => $"마법 공격 +{data.Amount:P0}", // 마법 공격 보정
                PassiveEffectKind.MaxHpPercent => $"최대 체력 +{data.Amount:P0}", // 최대 체력 보정
                PassiveEffectKind.DefensePercent => $"방어력 +{data.Amount:P0}", // 방어력 보정
                PassiveEffectKind.ResistancePercent => $"저항력 +{data.Amount:P0}", // 저항력 보정
                PassiveEffectKind.RecoveryPercent => $"회복량 +{data.Amount:P0}", // 회복량 보정
                PassiveEffectKind.Shield => $"보호막 +{data.Amount:0.##}", // 전투 시작 보호막
                _ => $"행동력 +{data.Amount:0.##}" // 전투 시작 행동력
            }; // 패시브 효과 이름 끝
            return $"고유 패시브 · {data.Id}\n{trigger} · {effect}"; // 식별자와 효과 조건 요약
        } // 패시브 상세 표시 끝
    } // 캐릭터 상세 화면 끝
} // 캐릭터 화면 영역 끝
