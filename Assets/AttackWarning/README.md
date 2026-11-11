# 전투 경고

벽돌색 삼각형과 아이보리 느낌표가 중앙에 한 번 튀어 오릅니다. 얇은 붉은 띠가 오른쪽에서 들어와 느낌표를 가로질러 왼쪽으로 빠집니다. 1920 기준 띠의 폭은 2600, 높이는 40입니다.

- 현재 구성: Prefabs/AttackWarning.prefab (중앙 경고 + 통과하는 띠)
- 띠만 사용: Prefabs/CyberpunkWarningSweep.prefab
- 시간: AttackWarning > Warning Duration (기본 1.05초)
- 폭·높이·위치: Visual/Central warning sweep
- 이동: WarningFeedback (MMF_Player) > Sweep across warning
- 삼각형과 느낌표 색: Materials/SoftDanger.mat
- 띠 색: Materials/CyberpunkWarningSweep.mat

띠는 중앙 느낌표보다 나중에 그려져 실제로 그 위를 통과합니다. MMF_Player의 RectTransform 이동 피드백이 전체 재생 시간에 맞춰 이동을 제어합니다. 취소와 일시정지, 완료 이벤트는 기존 AttackWarning과 같습니다.

BattleScene에서 Pose Fight > Attack Warning > Preview Ring Warning을 선택하면 Play Mode에서 경고를 확인할 수 있습니다. 30fps 캡처는 Logs/AttackWarning/RingWarningFrames에 저장합니다.