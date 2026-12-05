using System.Collections.Generic; // 다시 사용하는 숫자 이미지 목록
using System.Globalization; // 고정된 숫자 스프라이트 순서
using UnityEngine; // 숫자 이미지의 위치와 크기
using UnityEngine.UI; // 턴 숫자 스프라이트 표시

namespace ProjectP.UI // 공통 화면 숫자 영역
{ // 숫자 화면 시작
    public sealed class HudNumberView : MonoBehaviour // 전투 턴과 수치를 숫자 그림으로 표시
    { // 숫자 표시 클래스 시작
        [SerializeField] private Sprite[] digitSprites; // 0부터 9까지 순서대로 배치한 숫자 이미지
        private readonly List<Image> digits = new List<Image>(); // 수치가 바뀔 때 재사용할 숫자 그림
        private int displayedNumber = -1; // 화면에 마지막으로 그린 수치

        public void Show(int number) // 지정한 양의 정수와 0 표시
        { // 전체 숫자 갱신 시작
            number = Mathf.Max(0, number); // HUD의 수치 표시 범위 적용
            if (number == displayedNumber) return; // 같은 숫자의 반복 그리기 생략
            displayedNumber = number; // 이번에 표시한 수치 보관
            var value = number.ToString(CultureInfo.InvariantCulture); // 스프라이트로 바꿀 십진수 자리
            var digitRoot = (RectTransform)transform; // 각 패널이 지정한 숫자 영역
            var slotWidth = Mathf.Min(digitRoot.rect.height * 0.72f, digitRoot.rect.width / value.Length); // 자릿수가 늘어나도 패널 안에 맞는 너비
            for (var index = 0; index < value.Length; index++) // 왼쪽 자리부터 숫자 그림 갱신
            { // 숫자 자리 설정 시작
                if (index == digits.Count) // 기존 이미지가 부족한 경우만 한 자리 추가
                { // 숫자 이미지 생성 시작
                    var slot = new GameObject($"Digit{index + 1}", typeof(RectTransform), typeof(Image)); // 입력을 받지 않는 숫자 표시 오브젝트
                    slot.layer = digitRoot.gameObject.layer; // 부모와 같은 UI 레이어
                    slot.transform.SetParent(digitRoot, false); // 턴 패널의 숫자 영역에 연결
                    var image = slot.GetComponent<Image>(); // 한 자리 숫자를 그릴 이미지
                    image.preserveAspect = true; // 가로세로가 다른 숫자 모양 유지
                    image.raycastTarget = false; // 다른 화면 조작 방해 방지
                    digits.Add(image); // 다음 턴에도 같은 자리 재사용
                } // 숫자 이미지 생성 끝
                var digit = digits[index]; // 현재 자리에 대응하는 이미지
                digit.sprite = digitSprites[value[index] - '0']; // 실제 숫자에 해당하는 그림 선택
                digit.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); // 숫자 영역 가운데 기준점
                digit.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); // 자릿수 배치의 고정 중심
                digit.rectTransform.sizeDelta = new Vector2(slotWidth, digitRoot.rect.height); // 지정 숫자 영역 안에 맞춘 크기
                digit.rectTransform.anchoredPosition = new Vector2((index - (value.Length - 1) * 0.5f) * slotWidth, 0f); // 여러 자리도 그룹 가운데 정렬
                digit.gameObject.SetActive(true); // 이번 턴 숫자에 필요한 자리 표시
            } // 숫자 자리 설정 끝
            for (var index = value.Length; index < digits.Count; index++) digits[index].gameObject.SetActive(false); // 현재 수치에 쓰지 않는 자리 숨김
        } // 전체 숫자 갱신 끝
    } // 숫자 표시 클래스 끝
} // 숫자 화면 끝
