using System; // 성장 오류 처리와 캐릭터 목록 정렬
using System.Collections.Generic; // 보유 캐릭터 버튼 보관
using System.IO; // 성장 저장의 접근 오류 처리
using System.Linq; // 현재 해금된 성장 후보
using ProjectP.Core; // 공용 재화와 진행 저장
using ProjectP.Data; // 캐릭터 능력치와 영구 스킬 강화
using TMPro; // 성장 화면과 강화 비용 문구
using UnityEngine; // 허브 성장 화면 컴포넌트
using UnityEngine.UI; // 선택과 강화 조작 버튼

namespace ProjectP.MainHub // 허브의 영구 성장 화면
{ // 성장 화면 영역 시작
    public sealed class GrowthPanel : MonoBehaviour // 레벨·경험치 확인과 대표 스킬 강화
    { // 성장 화면 시작
        [SerializeField] private MainHubScreen hub; // 강화 직후 공용 재화 표시 갱신
        [SerializeField] private Button characterTemplate; // 보유 캐릭터 선택 버튼 원본
        [SerializeField] private TMP_Text identity; // 성장 대상의 식별자·레벨·경험치
        [SerializeField] private TMP_Text stats; // 성장 수치를 반영한 다섯 능력치
        [SerializeField] private TMP_Text skill; // 선택 대상의 대표 스킬과 강화 레벨
        [SerializeField] private TMP_Text cost; // 다음 단계의 실제 공용 재화 비용
        [SerializeField] private TMP_Text feedback; // 강화 성공·실패 결과
        [SerializeField] private Button enhance; // 대표 스킬의 다음 단계 구매

        private readonly List<Button> buttons = new List<Button>(); // 성장 후보에 재사용할 버튼 공간
        private CharacterData[] owned = Array.Empty<CharacterData>(); // 현재 보유한 성장 대상
        private int selected; // 상세를 표시하는 보유 캐릭터 위치

        private void Awake() // 구매 요청을 실제 저장에 연결
        { // 성장 조작 시작
            enhance.onClick.AddListener(Enhance); // 선택한 대표 스킬 한 단계 강화
        } // 성장 조작 끝

        private void OnEnable() // 성장 메뉴 진입 시 최신 보유 캐릭터 반영
        { // 성장 목록 준비 시작
            var save = GameServices.Save.Data; // 실제 캐릭터 해금과 성장 재화
            var selectedId = selected < owned.Length ? owned[selected].Id : null; // 다시 표시할 앞선 선택
            owned = GameServices.Data.Database.Characters.Where(character => CharacterProfileService.IsOwned(save, character)) // 실제 등록한 보유 캐릭터
                .OrderBy(character => character.Id, StringComparer.Ordinal).ToArray(); // 캐릭터·편성 패널과 같은 순서
            selected = Math.Max(0, Array.FindIndex(owned, character => character.Id == selectedId)); // 기존 선택 또는 첫 캐릭터
            for (var i = buttons.Count; i < owned.Length; i++) // 추가로 필요한 선택 버튼만 생성
            { // 성장 후보의 실제 버튼 생성 시작
                var index = i; // 선택 버튼의 보유 캐릭터 위치
                var button = Instantiate(characterTemplate, characterTemplate.transform.parent); // 공통 후보 버튼 복제
                button.name = $"GrowthCharacter{i + 1:00}"; // 목록에서 선택할 캐릭터 버튼 이름
                button.onClick.AddListener(() => SelectCharacter(index)); // 상세를 표시할 실제 보유 캐릭터 선택
                buttons.Add(button); // 메뉴 재진입 시 재사용할 후보
            } // 성장 후보의 실제 버튼 생성 끝
            Render(); // 보유 목록과 현재 대표 스킬 강화 정보
        } // 성장 목록 준비 끝

        private void SelectCharacter(int index) // 확인할 성장 후보 선택
        { // 성장 후보 선택 시작
            if (index >= owned.Length) return; // 화면의 비어 있는 버튼 조작 제외
            selected = index; // 게임 진행에서 읽을 캐릭터
            Render(); // 레벨·스탯·대표 스킬 화면 갱신
        } // 성장 후보 선택 끝

        private void Render(string message = "") // 성장 상세와 실제 강화 가능 여부 갱신
        { // 성장 화면 표시 시작
            for (var i = 0; i < buttons.Count; i++) // 현재 보유한 캐릭터 목록 반영
            { // 개별 후보 버튼 표시 시작
                var button = buttons[i]; // 목록에 위치한 보유 후보 선택 버튼
                button.gameObject.SetActive(i < owned.Length); // 보유하지 않은 목록 위치 감춤
                if (i >= owned.Length) continue; // 빈 버튼의 이름 설정 생략
                button.GetComponentInChildren<TMP_Text>(true).text = owned[i].Id; // 실제 캐릭터 식별자 표시
                button.interactable = i != selected; // 상세를 표시 중인 캐릭터 구분
            } // 개별 후보 버튼 표시 끝
            var save = GameServices.Save.Data; // 현재 영구 성장과 잔액
            var character = selected < owned.Length ? owned[selected] : null; // 표시 대상이 없으면 빈 상태
            var progress = character != null ? CharacterProfileService.FindProgress(save, character.Id) : null; // 보유 캐릭터의 실제 기록
            var representative = character != null ? CharacterProfileService.RepresentativeSkill(character, progress) : null; // 다음 편성에 적용할 대표 스킬
            var level = representative != null ? CharacterProfileService.SkillLevel(progress, representative.Id) : 0; // 저장에서 읽은 현재 스킬 레벨
            var price = SkillEnhancement.Cost(level); // 개별 레벨의 공유 재화 비용
            identity.text = character != null ? $"{character.Id} · {CharacterPanel.FormatExperience(progress)}" : "성장할 캐릭터를 선택하세요."; // 영구 레벨과 다음 경험치 표시
            stats.text = character != null ? CharacterPanel.FormatStats(character, progress) : string.Empty; // 기본·현재·성장치 표시
            skill.text = representative != null ? $"{representative.Id} · Lv. {level}\n{representative.EffectPreviewName}" : "대표 스킬 없음"; // 성장하는 실제 보유 스킬
            cost.text = price > 0 ? $"강화 비용 {price} GrowthCurrency" : level == SkillData.MaxEnhanceLevel ? "최대 강화 단계" : ""; // 실제 강화 구매 비용 또는 상한
            enhance.interactable = progress != null && price > 0 && save.permanentCurrency >= price; // 강화할 스킬과 충분한 잔액 검사
            feedback.text = message; // 최근 강화 결과 안내
        } // 성장 화면 표시 끝

        private void Enhance() // 강화와 공용 재화 차감을 한 번에 저장
        { // 대표 스킬 강화 요청 시작
            if (!enhance.interactable) return; // 이미 한도에 닿았거나 비용이 부족한 요청 거부
            var service = GameServices.Save; // 실제 프로필에서 사용하는 저장 서비스
            var candidate = service.CopyForUpdate(); // 현재 데이터와 분리한 강화 후보
            if (!SkillEnhancement.TryEnhanceRepresentative(candidate, owned[selected])) // 비용과 유효한 대표 스킬 다시 확인
            { // 변경 준비 실패 시작
                Render("대표 스킬과 성장 재화를 확인하세요."); // 현재 프로필의 강화 가능 상태 새 표시
                return; // 유효하지 않은 강화 지급 차단
            } // 변경 준비 실패 끝
            try // 성장 레벨과 잔액을 동시에 확정
            { // 대표 스킬 저장 시작
                service.Commit(candidate); // 영구 진행의 차감과 레벨을 한 파일에 반영
            } // 대표 스킬 저장 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 파일을 쓸 수 없는 경우
            { // 강화 저장 오류 안내 시작
                Render("대표 스킬 강화를 저장하지 못했습니다."); // 이전 프로필의 현재 잔액과 성장 표시
                return; // 다음 재시도에서 같은 비용 확인
            } // 강화 저장 오류 안내 끝
            hub.RefreshProgress(); // 허브와 성장 패널의 공용 재화 즉시 갱신
            Render("대표 스킬을 강화했습니다."); // 저장한 강화 레벨과 다음 비용 표시
        } // 대표 스킬 강화 요청 끝
    } // 성장 화면 끝
} // 성장 화면 영역 끝
