# 공격 예고 — 블러 삼각형

BattleScene에서 Play 후 **Space**를 누르면 부드럽게 번지는 삼각형 위험 아이콘이 나타나고, 기본 **1.05초** 뒤 기존 공격을 실행합니다.

프레임, 문구, 타이머, 화면 테두리 효과 없이 아이콘 하나만 표시합니다. MMF_Player의 `Soft fade`와 `Gentle pulse`로 나타남·사라짐과 작은 크기 변화를 제어합니다.

- 시간: 씬의 `AttackWarning > Warning Duration`
- 위치·크기: 프리팹의 `Visual/Danger icon > Rect Transform`
- 색·블러 강도: `Assets/AttackWarning/Materials/SoftDanger.mat > Color / Blur`
- 재생: `AttackWarning.PlayWarning()`
- 취소: `AttackWarning.CancelWarning()`
- 공격 연결: `AttackWarning.OnAttackReady`에 실제 공격 메서드 등록

`TestDamageLogic`에는 완료 이벤트가 코드로 연결되어 있습니다. MMF_Player의 `OnComplete → CompleteWarning` 연결은 유지해야 합니다. 중복 재생 요청은 무시하고, 취소·비활성화 시 예약한 공격을 취소하며, 일시정지 시 연출과 공격 대기를 함께 멈춥니다.

`Pose Fight > Attack Warning > Install And Verify`에서 현재 BattleScene의 공격 연결을 검사할 수 있습니다. 이 메뉴는 프리팹과 블러 머티리얼을 기본 구성으로 재생성합니다. 결과와 캡처는 프로젝트의 `Logs/AttackWarning`에 저장됩니다.