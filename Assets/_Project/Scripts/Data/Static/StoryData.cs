using System.Collections.Generic; // 순서대로 읽는 대화 페이지
using UnityEngine; // 스토리 설정과 이미지 원본

namespace ProjectP.Data // 스토리 방의 원본 데이터
{ // 스토리 데이터 영역 시작
    [CreateAssetMenu(fileName = "Story", menuName = "Project P/Story Data")] // 스토리 원본 생성 메뉴
    public sealed class StoryData : ScriptableObject // 방에서 재생할 짧은 장면
    { // 스토리 에셋 시작
        [SerializeField] private string id; // 스테이지 방에 연결한 장면 키
        [SerializeField] private string title; // 화면에 표시할 장면 이름
        [SerializeField] private Sprite illustration; // 중앙에 표시할 이미지
        [SerializeField] private string completionFlag; // 끝까지 읽은 장면의 세션 플래그
        [SerializeField, TextArea] private List<string> pages = new List<string>(); // 순서대로 표시할 대화와 환경 설명

        public string Id => id; // 방 원본과 일치할 식별자
        public string Title => title; // 현재 장면 표기
        public Sprite Illustration => illustration; // 선택적인 장면 이미지
        public string CompletionFlag => completionFlag; // 런 안에서 기록할 완료 키
        public IReadOnlyList<string> Pages => pages; // 이어하기에서 읽던 위치를 복원할 대화 목록
    } // 스토리 에셋 끝
} // 스토리 데이터 영역 끝
