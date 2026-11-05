# 중앙 경고를 훑고 지나가는 긴 띠

중앙 삼각형·느낌표 위를 가로지르는 긴 붉은 띠가 오른쪽 화면 밖에서 들어와 왼쪽 화면 밖으로 통과합니다. 화면 가장자리에 정지하는 알림창이나 문구는 없습니다. 띠는 1920 기준 폭 2600, 높이 80으로, 사선 앞머리와 뒤로 옅어지는 잔상을 사용합니다.

- 현재 구성: Prefabs/AttackWarning.prefab (중앙 경고 + 통과하는 띠)
- 띠만 사용: Prefabs/CyberpunkWarningSweep.prefab
- 시간: AttackWarning > Warning Duration (기본 1.05초)
- 폭·높이·위치: Visual/Central warning sweep
- 이동: WarningFeedback (MMF_Player) > Long ribbon / sweep across central warning
- 색: Materials/CyberpunkWarningSweep.mat

띠는 중앙 느낌표보다 나중에 그려져 실제로 그 위를 통과합니다. MMF_Player의 RectTransform 이동 피드백이 전체 재생 시간에 맞춰 이동을 제어합니다. 취소와 일시정지, 완료 이벤트는 기존 AttackWarning과 같습니다.

Pose Fight > Attack Warning > Apply And Preview Cyberpunk에서 현재 씬 적용과 검증, 30fps 캡처를 실행할 수 있습니다. 기록은 프로젝트 Logs/AttackWarning/SweepFrames에 저장합니다.