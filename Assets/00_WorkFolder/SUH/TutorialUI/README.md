# 진 트레이너 튜토리얼

## 실행

- 첫 실행은 PAP의 MainMenu에서 시작한다. 에디터에서는 첫 재생만 TutorialScene으로 연결한다. 빌드에서는 MainMenu 안에 TutorialGym을 생성한다.
- 완료 여부는 PlayerPrefs의 `SUH.CoachTutorial.v1`에 저장한다. 저장값을 지우지 않고 다시 보려면 `_Scenes/TutorialScene.unity`를 직접 재생한다.
- 대사는 다음 버튼, Space 또는 Enter로 넘긴다. 카메라를 보정한 뒤에는 왼손과 오른손 잽도 사용할 수 있다. 카메라 동의 선택에는 동작 인식을 사용하지 않는다.
- 카메라 없이 보기를 선택하면 시범, 판정, 스테이지 안내를 볼 수 있다. 카메라가 필요한 SelectScene은 보정을 마친 다음에만 열린다.
- 연습은 기술별로 3회다. 공격은 어느 손이든 인정하며 슬립은 방향을 구분한다. 연습을 건너뛰거나 시범만 보면 마지막에 REVIEW가 표시된다.

## 리그와 씬 관리

`Prefabs/TutorialSession.prefab`의 Coach가 Jin_Trainer와 11개 클립을 참조한다. 진은 Mixamo 뼈대를 쓰며 원본 복서는 CC_Base 뼈대를 쓴다. 원본의 손목, 팔꿈치, 어깨, 발 위치를 읽고 진의 팔다리 길이에 맞춰 회전을 계산한다. 앉기와 일어서기, 더킹과 슬립은 진 전용으로 생성한다. 기술 카드와 연습 창에서는 별도 카메라가 같은 모델로 플레이어 동작을 보여 준다.

Unity의 **PoseFight → Tutorial UI** 메뉴에서 필요한 항목만 실행한다.

- **Bake Jin Motions**는 진의 리그나 원본 모션을 바꾼 뒤 사용한다. Jin 폴더의 생성 클립을 다시 쓴다.
- **Build Coach Session**은 배틀 카메라 구성을 다시 가져올 때 사용한다. 현재 BattleScene의 미리보기 패널과 인식기를 복제하므로 배틀 씬에서 빠진 가이드도 함께 빠진다.
- **Export First Visit**은 TutorialScene의 배치나 조명을 바꾼 뒤 씬을 저장하고 실행한다. 저장된 씬을 읽어 빌드 첫 방문용 `Resources/SUH/TutorialGym.prefab`을 갱신한다.

기존 공격 원본이나 PAP 씬을 편집하지 않는다. 빌드할 때만 메뉴 사본의 인식기를 끈 상태로 두고, 튜토리얼을 완료한 다음 실행부터 메뉴가 다시 켠다.
