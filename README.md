# PoseFightGame

GitHub에서 프로젝트를 받은 뒤, Unity를 열기 전에 저장소 루트에서 아래 명령을 한 번 실행합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Setup-MediaPipe.ps1
```

스크립트는 공식 MediaPipe 0.16.3 패키지의 SHA-256을 확인한 뒤 `ThirdParty` 폴더에 저장합니다. 패키지 파일은 PC마다 내려받으며 Git에는 추가하지 않습니다. 설치가 끝나면 Unity Hub에서 프로젝트를 엽니다.
