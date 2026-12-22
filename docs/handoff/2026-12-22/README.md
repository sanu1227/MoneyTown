# 실력겜 이어서 하기 · 2026-12-22 14시 26분 KST

> **재개 완료** · 아래 패치 적용과 검증을 마쳤다. 다음 작업은 [현재 인수인계](../README.md)에서 확인한다.

사용자 요청으로 개발과 검사를 중지했다. 사용자가 재개를 요청하면 첫 번째 항목부터 이어간다. 새 콘텐츠 추가는 보류한다. 순수 운, 공유 체력, 동시 턴제와 결과 공개 순서를 유지한다.

- 마지막 Windows 배포판은 `v0.68.0-preview` 태그의 `0544721`이다. 로컬 `dist/Festival/Sillyeok.exe`와 `dist/Sillyeok-PC-0.68.0-preview.zip`은 이 버전이다. GitHub에 새 릴리스 파일은 올리지 않았다.
- 이후 [핀볼 연출](../../art-concepts/play/turn-pinball.png)과 공격자 고정은 `1d9bd80`, 이름표와 발밑 표시 조정은 `1d2d26f`에 있다. 최신 실행 화면은 로컬 FestivalQA 쪽이다. 편집기와 빌드 규칙은 루트 AGENTS.md를 따른다.
- 전체 기록은 로컬 `dist/실력겜-완료작업.html`에서 확인한다. 커밋 후 `node scripts/Build-FestivalHistory.cjs`로 갱신할 수 있다.

## 1. 마지막 이름표 수정부터 검증

Unity Check와 FestivalQA 빌드는 통과했다. `1d2d26f`의 Crowd 네 묶음 중 두 묶음에서 사용자가 작업 종료를 요청했다. eb53645f12의 중단 표시는 수동 종료 결과다. 뒤의 Actions와 Gauges는 실행하지 않았다. 프로젝트 루트 PowerShell에서 다음 순서로 재개한다. QA 실행판이 없거나 소스가 바뀌었으면 먼저 `./Build-Unity.ps1 -Target Check`, `./Build-Unity.ps1 -Target FestivalQA`를 실행한다.

```powershell
Get-PSDrive C
./scripts/Test-Festival.ps1 -Mode Crowd -Width 1280 -Height 720 -CrowdSets 4
./scripts/Test-Festival.ps1 -Mode Actions -Width 800 -Height 450 -SavePrefixes pinball
./scripts/Test-Festival.ps1 -Mode Gauges -Width 960 -Height 540 -GaugeSets 1
Get-PSDrive C
```

- `PlayerLabels.cs`의 FitName으로 좁은 빈자리를 찾는다. 직전 네 묶음에서 턴제 5,203장, 발밑 표시 가림 0건, 말풍선 큰 이동 1,046회, 이름표 최대 가로 거리 368.5였다. 최종본의 covered, jumps, offset, wide와 turn-wide-name 캡처가 있으면 비교한다. 시후가 꿀꺽통을 차는 turns-pinball-land에서 보리 이름표가 시후 발밑 표시를 피하는지 본다.
- 저장공간은 마지막 확인 시 약 72GiB 남았다. 검사 도중 Checks 전체가 약 32GiB였으므로 재개 전 실제 사용량과 보관 표시를 확인한다. 이전 자동 승인 검토에서 삭제가 거부된 임시 폴더는 보존했다. 원본, 저장 데이터, 배포 ZIP, 완성 영상과 보관 표시가 있는 파일을 지킨다.

## 2. 네 캐릭터가 힘을 모으는 동작과 효과음

[crew-spring.patch](crew-spring.patch)는 적용 전 초안이다. 저장 시점에 `git apply --check`만 통과했다. 긴 기본 행동에서 몸을 낮추고, 합동기에서는 동료가 조금 뒤따라 준비한다. 핀볼 장전음은 기본 행동에 한 번만 재생하도록 작성했다. 기존 합동기 전용음은 유지한다.

재개할 때 기존 변경을 확인하고 `git apply --check docs/handoff/2026-12-22/crew-spring.patch`가 성공하면 같은 명령에서 `--check`만 빼서 적용한다. Unity Check, FestivalQA, Actions, Sound, Sight를 실행한다. 발 고정, 축소·끄기, 배속과 4인 방에서 중복음과 조기 결과 공개를 확인한다. 아직 컴파일하거나 플레이하지 않았다.

## 3. 첫 원정에서 한 번에 읽을 내용 줄이기

[gear-preview.tsv](gear-preview.tsv)에 기존 16계열의 장비 112개를 두 줄씩 요약했다. 문구와 수치는 초안이다. `NightCatalog`와 `NightKit.CardCode`의 기존 설명 및 판정과 다시 대조한다. 첫 장비의 50%는 먼저 발동하는 순서의 확률이다. 두 번째는 남은 한 장이다.

`FirstGear.cs`의 GearOption에서 짧은 효과를 우선 보여 주고 마우스 또는 키보드로 가리키면 전체 `C.Info`를 읽게 한다. 직원증, 동료 장비, P 승률 상세, V 전체 보기와 첫 읽기 대기는 유지한다. `NightProbe.cs`의 CheckFirstGear와 CheckKitLabels를 두 상태에 맞춰 검증한다. Night 검사와 800×450 화면에서 112개 이름과 설명을 모두 확인한다. 게임에는 아직 반영하지 않았다.
