using System; // 편성 변경과 파일 예외 처리
using System.Collections.Generic; // 선택 후보 버튼 재사용
using System.IO; // 저장 파일 오류 처리
using System.Linq; // 보유 캐릭터 목록과 편성 비교
using ProjectP.Core; // 현재 게임 진행과 저장
using ProjectP.Data; // 편성 검증과 캐릭터 데이터
using TMPro; // 대표 스킬·패시브 안내
using UnityEngine; // 메인 허브 패널 컴포넌트
using UnityEngine.UI; // 편성 버튼과 후보 목록

namespace ProjectP.MainHub // 메인 허브 파티 편성 화면
{ // 편성 화면 영역 시작
    public sealed class PartyFormationPanel : MonoBehaviour // 네 자리의 선택과 저장 처리
    { // 편성 화면 시작
        [SerializeField] private Button[] slots; // 메인 한 곳과 패시브 세 곳
        [SerializeField] private TMP_Text[] slotNames; // 각 자리의 캐릭터와 대표 스킬 라벨
        [SerializeField] private Button candidateTemplate; // 보유 후보 목록의 공통 버튼
        [SerializeField] private Button clearSlot; // 선택한 편성 자리 비우기
        [SerializeField] private Button confirm; // 완성한 네 자리 저장
        [SerializeField] private TMP_Text passive; // 선택한 자리에 적용되는 패시브
        [SerializeField] private TMP_Text feedback; // 편성 오류와 저장 상태

        private readonly List<Button> candidates = new List<Button>(); // 활성화할 기존 보유 후보 버튼
        private CharacterData[] owned; // 저장 상태에 맞는 보유 후보
        private string[] draft; // 저장하기 전 사용자가 편집하는 네 자리
        private int selectedSlot; // 현재 수정 중인 메인 또는 패시브 자리

        private void Awake() // 슬롯과 확정 버튼의 사용자 조작 연결
        { // 편성 조작 초기화 시작
            for (var i = 0; i < slots.Length; i++) // 메인과 패시브 자리 조작 연결
            { // 편성 자리 연결 시작
                var index = i; // 클릭한 편성 자리 번호
                slots[i].onClick.AddListener(() => SelectSlot(index)); // 해당 자리 편집
            } // 편성 자리 연결 끝
            clearSlot.onClick.AddListener(ClearSelected); // 선택한 슬롯 비우기
            confirm.onClick.AddListener(Confirm); // 검증된 편성 확정
        } // 편성 조작 초기화 끝

        private void OnEnable() // 같은 허브에서 돌아왔을 때 보유 정보 확인
        { // 편성 화면 열기 시작
            var save = GameServices.Save.Data; // 실제 저장의 해금과 직전 확정 편성
            draft ??= PartyFormation.ReadSavedChoices(save); // 편집 중에는 현재 선택 유지
            owned = GameServices.Data.Database.Characters.Where(character => CharacterProfileService.IsOwned(save, character)) // 보유하고 등록된 후보만 표시
                .OrderBy(character => character.Id, StringComparer.Ordinal).ToArray(); // 캐릭터 창과 같은 정렬
            for (var i = candidates.Count; i < owned.Length; i++) // 새로 필요한 후보 버튼만 만들기
            { // 보유 후보 초기 연결 시작
                var index = i; // 목록의 후보 위치
                var button = Instantiate(candidateTemplate, candidateTemplate.transform.parent); // 목록 프리팹에서 선택 버튼 복사
                button.name = $"PartyCandidate{i + 1:00}"; // 보유 목록의 개별 선택 버튼 이름
                button.onClick.AddListener(() => ChooseCandidate(index)); // 현재 자리에 이 캐릭터 배치
                candidates.Add(button); // 다시 열 때 재사용할 버튼 등록
            } // 보유 후보 초기 연결 끝
            Render(); // 기존 또는 편집 중인 파티 표시
        } // 편성 화면 열기 끝

        private void SelectSlot(int index) // 이번 입력으로 편집할 역할 선택
        { // 슬롯 선택 시작
            selectedSlot = index; // 목록에서 선택한 역할 위치
            Render(); // 슬롯과 선택 가능한 후보 변경
        } // 슬롯 선택 끝

        private void ClearSelected() // 편성 후보를 바꿀 수 있도록 자리 비우기
        { // 슬롯 비우기 시작
            draft[selectedSlot] = null; // 선택한 메인 또는 패시브 값 제거
            Render(); // 빈자리 안내와 저장 버튼 잠금
        } // 슬롯 비우기 끝

        private void ChooseCandidate(int index) // 현재 자리에 보유 캐릭터 지정
        { // 캐릭터 지정 시작
            if (index >= owned.Length) return; // 현재 숨겨진 후보 조작 제외
            var id = owned[index].Id; // 선택한 실제 캐릭터
            var occupied = Array.IndexOf(draft, id); // 다른 자리에서 사용 중인지 확인
            if (occupied >= 0 && occupied != selectedSlot) // 메인과 패시브 사이의 중복 검사
            { // 중복 지정 거부 시작
                Render("이미 다른 자리에 편성된 캐릭터입니다."); // 선택을 그대로 두고 중복 안내
                return; // 다른 슬롯의 캐릭터 유지
            } // 중복 지정 거부 끝
            draft[selectedSlot] = id; // 사용자가 선택한 자리에 보유 후보 지정
            Render(); // 슬롯과 편성 검증 상태 표시
        } // 캐릭터 지정 끝

        private void Render(string message = null) // 선택한 역할과 보유 후보 상태 표시
        { // 편성 화면 갱신 시작
            var save = GameServices.Save.Data; // 실제 확정 편성 및 캐릭터 성장 정보
            var database = GameServices.Data.Database; // 캐릭터와 스킬 정의 카탈로그
            for (var i = 0; i < slots.Length; i++) // 역할 순서대로 슬롯 내용 표시
            { // 각 편성 자리 갱신 시작
                var character = database.GetCharacter(draft[i]); // 현재 자리에 지정한 정의
                var role = i == 0 ? "메인" : $"패시브 {i}"; // 메인 한 명과 패시브 자리 번호
                var skill = character != null ? CharacterProfileService.RepresentativeSkill(character, CharacterProfileService.FindProgress(save, character.Id)) : null; // 실제 성장에 맞는 대표 스킬
                slotNames[i].text = character != null ? $"{role} · {character.Id}\n대표 스킬 · {skill?.Id ?? "미지정"}" : $"{role} · 빈자리"; // 역할과 현재 대표 스킬 안내
                slots[i].interactable = i != selectedSlot; // 현재 편집 중인 역할 표시
            } // 각 편성 자리 갱신 끝
            for (var i = 0; i < candidates.Count; i++) // 목록의 현재 보유 후보 상태 반영
            { // 보유 후보 갱신 시작
                var button = candidates[i]; // 기존 목록 버튼
                button.gameObject.SetActive(i < owned.Length); // 보유하지 않은 이전 후보 숨김
                if (i >= owned.Length) continue; // 비어 있는 후보의 문구 생략
                var id = owned[i].Id; // 이 목록 버튼의 캐릭터
                button.GetComponentInChildren<TMP_Text>(true).text = id; // 보유 캐릭터 식별자 표시
                button.interactable = Array.IndexOf(draft, id) == -1; // 현재 편성의 중복 선택 방지
            } // 보유 후보 갱신 끝
            var current = database.GetCharacter(draft[selectedSlot]); // 현재 역할에서 확인할 캐릭터
            passive.text = selectedSlot == 0 ? "메인 자리 · 대표 스킬 사용" : CharacterPanel.DescribePassive(current?.Passive); // 패시브 자리에서 활성화되는 효과 안내
            clearSlot.interactable = !string.IsNullOrWhiteSpace(draft[selectedSlot]); // 비어 있는 자리의 중복 제거 방지
            var valid = PartyFormation.TryCreateSnapshot(database, save, draft, out _, out var error); // 전투와 같은 규칙으로 실제 편성 확인
            confirm.interactable = valid && !draft.SequenceEqual(PartyFormation.ReadSavedChoices(save)); // 유효하게 바뀐 편성만 저장 가능
            feedback.text = message ?? (valid ? string.Empty : Explain(error)); // 실패 원인 또는 현재 조작 결과 표시
        } // 편성 화면 갱신 끝

        private void Confirm() // 네 자리 검증 후 게임 진행에 편성 저장
        { // 파티 저장 시작
            if (!confirm.interactable) return; // 변경하지 않았거나 유효하지 않은 후보 차단
            var service = GameServices.Save; // 실제 영구 진행 저장 서비스
            var candidate = service.CopyForUpdate(); // 성공하기 전까지 분리된 저장 사본
            if (!PartyFormation.TrySaveChoices(GameServices.Data.Database, candidate, draft, out var error)) // 새 진행의 보유 상태와 역할 재검사
            { // 저장 직전 검증 실패 시작
                Render(Explain(error)); // 저장하지 못한 편성 원인 표시
                return; // 유효하지 않은 데이터의 저장 차단
            } // 저장 직전 검증 실패 끝
            try // 파일과 메모리 진행을 함께 확정
            { // 진행 저장 시작
                service.Commit(candidate); // 네 자리를 한 번에 영구 반영
            } // 진행 저장 끝
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) // 파일 접근 및 쓰기 오류 처리
            { // 저장 실패 시작
                Debug.LogWarning(exception.Message); // 저장 실패 원인 로그
                Render("파티 편성을 저장하지 못했습니다."); // 사용자에게 재시도 가능한 상태 안내
                return; // 확정된 이전 편성 보존
            } // 저장 실패 끝
            Render("파티 편성을 저장했습니다."); // 다음 스테이지에 적용될 편성 표시
        } // 파티 저장 끝

        private static string Explain(PartyFormationError error) => error switch // 편성 검증 결과의 화면 안내
        { // 편성 오류 문구 시작
            PartyFormationError.WrongPartySize => "메인 1명과 패시브 3명을 채우세요.", // 구성되지 않은 편성 자리 안내
            PartyFormationError.DuplicateCharacter => "편성에 같은 캐릭터가 있습니다.", // 중복 편성 원인 안내
            PartyFormationError.CharacterUnavailable => "사용할 수 없는 캐릭터를 바꾸세요.", // 미해금이나 누락된 캐릭터 안내
            _ => "캐릭터의 성장 상태와 대표 스킬을 확인하세요." // 유효하지 않은 스킬 또는 레벨 안내
        }; // 편성 오류 문구 끝
    } // 편성 화면 끝
} // 편성 화면 영역 끝
