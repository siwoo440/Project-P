<!-- Project P README -->

---

# Project P

**보석을 이어 전투하는 로그라이크 턴제 전략 RPG**

세계 곳곳에 생긴 균열이 마력의 흐름을 무너뜨렸습니다. 파티를 편성해 무작위로 배치된 방을 탐색하고, 마력을 담은 보석으로 적과 싸우며 지역의 핵심을 정화합니다.

![Project P의 정식 전투 화면. 적 행동 예고, 6행 × 12열 퍼즐 보드와 대표 스킬 4개가 표시됩니다.](Docs/Screenshots/03-battle.png)

---

## 게임 방식

1. **파티 편성** — 시작 캐릭터 16명 중 메인 1명과 패시브 3명을 고릅니다. 네 캐릭터의 대표 스킬과 패시브 슬롯의 고유 효과를 조합하고, 챕터를 마치면 새 캐릭터를 해금합니다.
2. **스테이지 탐색** — 권장 레벨과 보상을 확인하고 입장합니다. 도전할 때마다 방이 새로 배치됩니다. 첫 스테이지는 입구를 포함해 6~8개 방이며, 클리어한 전투 방에 적이 다시 나타날 수 있습니다.
3. **보석 전투** — 6행 × 12열 보드에서 인접한 보석을 8방향으로 연결합니다. 물리·마법 보석은 공격, 회복 보석은 체력 회복, 혼돈 보석은 적 행동 지연, 균형 보석은 다음 턴의 행동력 증가에 사용합니다.
4. **턴 운영과 성장** — 기본 행동력은 6입니다. 같은 종류를 4개 연속으로 연결하면 콤보 효과가 발동하고, 5개 연속으로 연결하면 강화 보석이 생성됩니다. 연결로 피버를 채워 다음 턴의 행동력과 보석 효과를 늘리고, 클리어 보상으로 캐릭터와 대표 스킬을 성장시킵니다.

프로토타입은 **5개 챕터와 25개 스테이지**로 구성됩니다. 각 챕터의 5번째 스테이지에서 지역 진입, 사건 해결, 보스 전투, 핵심 회복을 진행합니다. 열린 스테이지와 클리어한 스테이지는 허브에서 언제든 도전할 수 있습니다.

RunCurrency는 상점과 이벤트에 사용합니다. 재등장한 적의 수치 보상은 최초 조우의 절반입니다. 스테이지 정산으로 얻은 영구 성장 재화는 허브에서 대표 스킬을 Lv.5까지 강화하는 데 사용합니다.

스테이지 입장, 방 이동, 상점·이벤트 선택과 전투 결과를 자동으로 저장합니다. 전투 도중 종료하거나 패배 후 재도전하면 같은 조우의 새 보드로 시작합니다. 클리어한 빈 방은 이동 화면으로, 중단한 스토리는 읽던 페이지로 이어집니다.

---

## 조작

| 행동 | 조작 |
| --- | --- |
| 보석 연결과 확정 | 마우스 왼쪽 버튼을 누른 채 보석 2개 이상을 이어 보드 안에서 놓기 |
| 이전 선택으로 되돌리기 | 드래그 중 이미 선택한 보석으로 돌아가기 |
| 연결 취소 | 보드 밖에서 놓기, 마우스 오른쪽 버튼, 또는 `Esc`. 우클릭은 설정에서 변경 |
| 적 대상·대표 스킬 | 적 카드 또는 스킬 버튼 클릭 |
| 턴 넘기기 | 전투 중 `턴 넘기기` 클릭 |
| 방 이동 | 탐색 화면에서 연결된 방향 버튼 클릭 |
| 조작 안내 | 첫 스테이지에서 자동 표시. 이후 Gameplay의 조작 안내 버튼으로 다시 열기 |

---

## 화면 구성

화면 30장은 현재 Unity 씬을 직접 렌더링한 캡처입니다. 기본 이미지는 1600 × 900, 울트라와이드 전투는 2100 × 900입니다.

---

### 시작 화면

| 00_Boot · 로딩 | 01_Title · 타이틀 |
| --- | --- |
| ![프로젝트 로고와 보석 엠블럼이 있는 로딩 화면](Docs/Screenshots/00-boot.png) | ![새 게임, 이어하기, 설정, 게임 종료가 있는 타이틀 화면](Docs/Screenshots/01-title.png) |

<details>
<summary>공통 설정과 새 게임 확인</summary>

| 공통 설정 | 새 게임 확인 |
| --- | --- |
| ![볼륨, 창 모드, 조작과 연출 줄이기를 조절하는 설정 화면](Docs/Screenshots/01-title-settings.png) | ![기존 진행이 있을 때 새 게임을 시작할지 확인하는 창](Docs/Screenshots/01-title-new-game-confirm.png) |

</details>

---

### 02_MainHub · 메인 허브

| 홈 · 진행 현황 | 캐릭터 · 보유 목록과 상세 |
| --- | --- |
| ![클리어 진행과 성장 재화, 스테이지 선택 버튼을 표시하는 허브 홈](Docs/Screenshots/02-hub-home.png) | ![캐릭터 목록, 유형 아이콘, 능력치, 스킬, 패시브를 표시하는 캐릭터 패널](Docs/Screenshots/02-hub-characters.png) |

| 성장 · 대표 스킬 강화 | 파티 편성 · 메인 1명과 패시브 3명 |
| --- | --- |
| ![캐릭터 레벨과 능력치, 대표 스킬 강화 비용 및 공용 재화를 표시하는 성장 패널](Docs/Screenshots/02-hub-growth.png) | ![메인 및 패시브 슬롯과 보유 캐릭터 후보를 표시하는 편성 화면](Docs/Screenshots/02-hub-formation.png) |

| 스테이지 선택 · 권장 레벨과 보상 | 입장 확인 · 확정 편성 |
| --- | --- |
| ![챕터별 스테이지와 권장 레벨, 보상을 표시하는 선택 화면](Docs/Screenshots/02-hub-stages.png) | ![메인과 패시브 편성을 확인하고 도전을 시작하는 화면](Docs/Screenshots/02-hub-stage-confirm.png) |

---

### 03_Gameplay · 탐색·전투·정산

| 탐색 · 연결된 방 이동 | 전투 · 적 행동 예고 |
| --- | --- |
| ![입구와 연결된 방으로 이동하는 탐색 화면](Docs/Screenshots/03-exploration.png) | ![적 카드와 공통 퍼즐 HUD가 배치된 전투 화면](Docs/Screenshots/03-battle.png) |

| 보석 연결 · 경로 표시 | 패배 · 같은 방 재도전 |
| --- | --- |
| ![인접한 보석 세 개를 고른 연결 경로와 선택 효과](Docs/Screenshots/03-gem-path.png) | ![전투 패배 후 같은 방에 다시 도전하는 패널](Docs/Screenshots/03-defeat.png) |

| 방 전투 보상 | 스테이지 클리어 정산 |
| --- | --- |
| ![승리한 방의 임시 재화를 표시하는 보상 화면](Docs/Screenshots/03-reward.png) | ![편성 캐릭터의 경험치와 성장 재화를 표시하는 클리어 화면](Docs/Screenshots/03-stage-clear.png) |

| 상점 · 진열과 갱신 | 이벤트 · 조건이 있는 선택 |
| --- | --- |
| ![RunCurrency로 상품을 사거나 진열을 갱신하는 상점](Docs/Screenshots/03-shop.png) | ![체력과 임시 재화에 영향을 주는 이벤트 선택](Docs/Screenshots/03-event.png) |

| 회복 · 메인 체력 | 스토리 · 지역 진입 |
| --- | --- |
| ![회복 가능한 체력을 표시하는 회복 방](Docs/Screenshots/03-recovery.png) | ![삽화와 대화가 있는 지역 진입 화면](Docs/Screenshots/03-story.png) |

| 첫 보스 · HP와 행동 예고 | 2페이즈 · 강화 방해 |
| --- | --- |
| ![제1지역 수호자의 체력, 페이즈와 다음 공격을 표시하는 화면](Docs/Screenshots/03-boss.png) | ![체력 50% 미만에서 보드 방해를 예고하는 보스](Docs/Screenshots/03-boss-phase2.png) |

| 보드 방해 · 잠긴 보석 | 핵심 회복 · 보스 승리 후 장면 |
| --- | --- |
| ![보스의 강화 방해로 잠긴 보석이 보이는 전투 화면](Docs/Screenshots/03-boss-lock.png) | ![정산 전 챕터의 핵심을 회복하는 대화](Docs/Screenshots/03-core.png) |

<details>
<summary>튜토리얼과 Gameplay 설정</summary>

| 첫 조작 안내 | 설정 |
| --- | --- |
| ![첫 스테이지의 조작 튜토리얼](Docs/Screenshots/03-tutorial.png) | ![탐색 화면 위에 열린 공통 설정 패널](Docs/Screenshots/03-settings.png) |

</details>

<details>
<summary>21:9 울트라와이드 전투</summary>

![2100×900에서 중앙 전투와 HUD 간격을 유지한 화면](Docs/Screenshots/03-battle-ultrawide.png)

</details>

---

### 90_Ending · 엔딩 씬

기획서에 따라 정식 엔딩 연출과 크레딧은 후속 제작 항목입니다. 현재 씬에는 기본 카메라와 조명이 배치되어 있습니다.

<details>
<summary>현재 엔딩 씬 캡처</summary>

![엔딩 씬의 현재 카메라 출력](Docs/Screenshots/90-ending.png)

</details>

---

### 개발용 검증 씬

| Dev_PuzzleTest · 퍼즐 규칙 검증 | Dev_BattleTest · 적과 전투 검증 |
| --- | --- |
| ![보석과 행동력 규칙의 퍼즐 개발 검증 화면](Docs/Screenshots/dev-puzzle.png) | ![적 배치, 사전 행동 표시, 턴 진행의 전투 개발 검증 화면](Docs/Screenshots/dev-battle.png) |

---

## 실행과 개발 기록

- Unity Hub에서 이 저장소를 **Unity 6000.3.21f1**로 엽니다.
- `Assets/_Project/Scenes/00_Boot.unity`를 열고 Play를 누릅니다. 게임은 Boot에서 타이틀을 거쳐 MainHub로 진행합니다.
- Unity Test Runner의 **EditMode**에서 퍼즐, 전투, 세션과 실제 씬 전환 테스트를 실행할 수 있습니다.
- [게임 기획서](https://docs.google.com/document/d/1hJNksh4wGaiMJcNdWm9G2PhJGs7tmS1sIrvnxYpz6sg/edit) · [일차별 개발 기록](Devlogs/) · [개발 규칙과 일정](CLAUDE.md)
