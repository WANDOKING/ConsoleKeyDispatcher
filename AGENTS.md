# AGENTS.md

콘솔 키 입력에 핸들러를 바인딩하는 .NET 라이브러리이며, NuGet 패키지 `ConsoleKeyDispatcher`로 배포됩니다.

## 배포 흐름

- 작업은 `develop`(또는 거기서 딴 브랜치)에서 하고, `main`으로 PR을 올립니다.
- `main`에 머지되는 순간 CI가 NuGet에 publish하고 `v{Version}` 태그를 push합니다. 그래서 `ConsoleKeyDispatcher.csproj`의 `<Version>`을 올리는 커밋이 곧 릴리스입니다.
- 버전은 SemVer를 따릅니다. public API의 이름·시그니처·동작이 바뀌면 메이저를 올립니다.
- 버전만 올리는 커밋은 `version: 버전 X.Y.Z 배포 준비` 형식으로 따로 만듭니다.
- nuget.org 패키지는 CI에서만 만듭니다. `ContinuousIntegrationBuild`가 CI에서만 켜져서 PDB의 소스 경로가 `/_/`로 정규화되기 때문입니다. 로컬에서 pack한 패키지에는 로컬 경로가 남습니다.

### 배포 절차

1. `develop`에서 `ConsoleKeyDispatcher/ConsoleKeyDispatcher.csproj`의 `<Version>` 한 줄만 바꿔 `version: 버전 X.Y.Z 배포 준비`로 커밋하고 push합니다.
2. `develop` → `main` PR을 `version X.Y.Z deploy` 제목으로 올립니다.
3. merge commit 방식으로 머지합니다. 5단계에서 `develop`을 fast-forward하려면 `main`에 `develop`의 커밋이 그대로 들어가야 합니다.
4. `main` push로 CI가 `build-and-test`(Debug·Release)를 거쳐 `publish` 잡을 실행합니다. `publish`는 `release` 환경에서 pack, nuget.org Trusted Publishing(`NuGet/login`으로 받은 1시간짜리 임시 키)으로 push, 머지 커밋에 `vX.Y.Z` 태그 push를 차례로 합니다. API 키 시크릿은 쓰지 않습니다. Actions에서 `publish` 잡 성공과 태그 생성을 확인합니다.
5. `develop`을 `main`의 머지 커밋으로 fast-forward하고(`git switch develop && git merge --ff-only origin/main && git push`) 다음 작업을 이어 갑니다.

## 빌드·패키징

- 솔루션이 `.slnx`라서 .NET 10 SDK가 필요합니다. 대상 프레임워크는 net8.0이므로 CI는 테스트용 8.0 런타임과 10.0 SDK를 함께 설치합니다.
- csproj의 패키지 메타데이터를 바꾸면 `dotnet pack` 후 nupkg 안의 nuspec에서 실제로 반영됐는지 확인합니다. 속성 이름이 틀리면 경고 없이 무시됩니다(예: `Tags`는 무시되고 `PackageTags`가 맞습니다).

## 커밋 메시지

`<type>: <한국어 요약>` 형식입니다. type은 `feat`, `fix`, `refactor`, `test`, `docs`, `ci`, `chore`, `version` 중 하나를 씁니다.

## 코드 규칙

- 빌드 경고 0개를 유지합니다. 루트의 `Directory.Build.props`에서 `TreatWarningsAsErrors`를 켜 두어 모든 프로젝트에서 경고가 곧 빌드 오류입니다. 서드파티 분석기 없이 .NET SDK 내장 분석기(`EnforceCodeStyleInBuild`, `AnalysisLevel`)만 씁니다. 규칙 조정은 억제 속성 대신 `.editorconfig`에서 합니다.
- 동기 API가 비동기 구현을 기다릴 때는 `.Result` 대신 `GetAwaiter().GetResult()`를 써서 예외가 `AggregateException`으로 감싸지지 않게 합니다.
- 콘솔 전용 라이브러리라 `SynchronizationContext`가 없으므로 `await`는 `ConfigureAwait` 없이 씁니다.
- 이벤트 인자는 `EventArgs`를 상속한 일반 클래스와 기존 생성자로 작성합니다. record는 `EventArgs`를 상속할 수 없고, 기본 생성자(primary constructor)는 매개변수가 readonly가 아니어서 쓰지 않습니다.
- XML 문서 주석과 코드 주석은 한국어, 예외 메시지는 영어로 씁니다.
- 코드나 속성 이름만 봐도 알 수 있는 내용을 되풀이하는 주석은 달지 않습니다. 주석은 코드만으로는 알 수 없는 이유나 제약이 있을 때만 씁니다.
- 파일 인코딩은 BOM 있는 UTF-8입니다(`.editorconfig`의 `charset = utf-8-bom`). 셸이나 스크립트로 새 파일을 만들면 BOM이 빠지기 쉬우니 확인합니다.
- `KeyDispatcher`는 전역 상태를 가진 static 클래스입니다. 새 상태를 추가하면 `Reset()`에서도 초기화하고, 테스트 클래스는 `[TestInitialize]`에서 `Reset()`을 호출합니다.
- 테스트를 위해 라이브러리 코드(`KeyDispatcher` 등)를 바꾸지 않습니다. 테스트용 internal 교체 지점이나 `InternalsVisibleTo`도 추가하지 않고, public API로 검증할 수 있는 범위만 테스트합니다.

## 문서

- `README.md`는 NuGet 패키지 페이지에도 그대로 실립니다. public API를 바꾸면 같은 커밋에서 README를 갱신합니다.
- README의 "예제 코드"는 `ConsoleKeyDispatcher.Example/Program.cs`의 `Main` 본문과 같게 유지합니다.
