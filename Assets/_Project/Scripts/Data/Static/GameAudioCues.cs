using System; // Unity 직렬화 호환
using UnityEngine; // 편집기에서 연결할 효과음

namespace ProjectP.Data // 정식 게임 효과음의 데이터
{ // 효과음 데이터 시작
    public enum GameSound // 실제 입력을 구분하는 효과음 이벤트
    { // 효과음 이벤트 시작
        GemSelect, // 경로에 보석 추가
        GemConfirm, // 유효한 경로 확정
        Attack, // 적에게 보석 피해 적용
        Hit, // 메인 캐릭터 피격
        Skill, // 대표 스킬 발동
        Fever, // 피버 시작
        Ui // 메뉴와 방 조작 확인
    } // 효과음 이벤트 끝

    [Serializable] // 공통 게임 데이터베이스에 저장할 효과음
    public sealed class GameAudioCues // 순서와 무관한 효과음 에셋 참조
    { // 효과음 목록 시작
        [SerializeField] private AudioClip gemSelect; // 보석 선택 클립
        [SerializeField] private AudioClip gemConfirm; // 보석 확정 클립
        [SerializeField] private AudioClip attack; // 공격 클립
        [SerializeField] private AudioClip hit; // 메인 피격 클립
        [SerializeField] private AudioClip skill; // 스킬 사용 클립
        [SerializeField] private AudioClip fever; // 피버 시작 클립
        [SerializeField] private AudioClip ui; // 일반 메뉴와 방 조작 클립

        public AudioClip Get(GameSound sound) => sound switch // 발동 사건에 연결된 실제 PCM 클립
        { // 효과음 키 확인 시작
            GameSound.GemSelect => gemSelect, // 보석 추가
            GameSound.GemConfirm => gemConfirm, // 경로 확정
            GameSound.Attack => attack, // 적 피격
            GameSound.Hit => hit, // 플레이어 피격
            GameSound.Skill => skill, // 대표 스킬
            GameSound.Fever => fever, // 피버 발동
            GameSound.Ui => ui, // 메뉴 조작
            _ => null // 등록하지 않은 효과음
        }; // 효과음 키 확인 끝
    } // 효과음 목록 끝
} // 효과음 데이터 끝
