# Shooting Galaxy

C# Windows Forms로 만든 세로 스크롤 슈팅 게임입니다.

## 바로 플레이
- 🌐 **브라우저에서 플레이**: https://caseeeeeeee.github.io/ShootingGalaxy/
- 💾 **Windows 실행파일 다운로드**: [Releases](https://github.com/caseeeeeeee/ShootingGalaxy/releases/latest)에서 `ShootingGalaxy-win-x64.zip`을 받아 압축을 풀고 `ShootingGalaxy.exe`를 실행하세요. .NET을 설치하지 않아도 됩니다.
  - 처음 실행할 때 Windows SmartScreen 경고가 뜨면 **추가 정보 → 실행**을 누르세요.

## 소스에서 실행
.NET 10 SDK가 필요합니다.

```
dotnet run
```

웹 버전 코드는 [`docs/index.html`](docs/index.html)에 있습니다.

## 조작
| 키 | 동작 |
|---|---|
| ← → ↑ ↓ | 이동 |
| Space | 공격 |
| Enter | 시작 / 재시작 |
| R | 메인 화면 |
| Q | 종료 |

## 기능
- 목숨 3개, 피격 후 잠깐 무적
- 일반 적 4종: Sway(조준 1발), Spread(3방향), Curve(곡선 비행), Turret(원형 탄)
- 5000점 또는 90초가 지나면 WARNING 후 보스 등장
- 보스는 체력에 따라 3페이즈로 패턴 변화 (부채꼴 → 나선 → 원형 + 연사)
- 보스 처치 시 보너스 점수, 목숨 1개 회복, 다음 스테이지로 난이도 상승
- 흐르는 별 배경
