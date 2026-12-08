# Shooting Galaxy

C# Windows Forms로 만든 세로 스크롤 슈팅 게임입니다.

## 바로 플레이
- 🌐 **브라우저에서 플레이**: https://caseeeeeeee.github.io/ShootingGalaxy/
- 💾 **Windows 실행파일 다운로드**: [Releases](https://github.com/caseeeeeeee/ShootingGalaxy/releases/latest)에서 `ShootingGalaxy-win-x64.zip`을 받아 압축을 풀고 `ShootingGalaxy.exe`를 실행하세요. .NET을 설치하지 않아도 됩니다.
  - 처음 실행할 때 Windows SmartScreen 경고가 뜨면 **추가 정보 → 실행**을 누르세요.

## 소스에서 실행
.NET 10 SDK가 필요합니다. Visual Studio 2026에서 `ShootingGalaxy.sln`을 열고 F5로 실행하거나, 이 폴더에서 다음을 실행합니다.

```
dotnet run --project ShootingGalaxy
```

## 폴더 구성
```
ShootingGalaxy.sln
ShootingGalaxy/
├─ Program.cs                  프로그램 시작점
├─ Entities/                   게임 개체 데이터
│  ├─ Star.cs                  배경 별
│  ├─ Bullet.cs                플레이어·적 탄
│  ├─ Enemy.cs, EnemyType.cs   일반 적과 종류(Sway/Spread/Curve/Turret)
│  ├─ Boss.cs                  보스(체력에 따른 3페이즈)
│  └─ Particle.cs              폭발 입자
└─ Forms/                      게임 창(partial class로 역할별 분리)
   ├─ GameForm.cs              상수, 상태 필드, 초기화, 게임 시작
   ├─ GameForm.Input.cs        키보드 입력
   ├─ GameForm.Update.cs       메인 루프, 플레이어 이동·발사
   ├─ GameForm.Enemies.cs      적 생성·패턴, 보스전, 탄막
   ├─ GameForm.Collision.cs    충돌 판정, 점수, 목숨
   ├─ GameForm.Effects.cs      폭발 효과
   └─ GameForm.Rendering.cs    화면 그리기(GDI+)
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
- 보스를 쓰러뜨리면 GAME CLEAR! 화면과 함께 게임 종료 (Enter로 다시 시작)
- 문자(ASCII) 그래픽 버전: https://github.com/caseeeeeeee/ShootingGalaxyASCII
- 흐르는 별 배경
