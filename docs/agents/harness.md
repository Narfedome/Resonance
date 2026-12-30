# Test harness

The verification contract of this project. The `check-contract.sh` script of the Izanagi plugin, run by `/izanagi:init`, compares this file with `scripts/check.sh`, the CI and `scripts/dev.sh`.

- **Type**: mobile.
- **Target systems**: linux,windows.
- **Manual test**: `dotnet build Resonance/Resonance.csproj -f net10.0-android -t:Run`.
- **Deployment**: to define.
- **Security domains**: supply-chain.

## Components

| Name | Path | Stack | Launch |
| --- | --- | --- | --- |
| csharp | `.` | csharp |  |

- component: csharp | . | csharp |

## Test layers

`scripts/check.sh` runs the unit and integration layers of each component. `scripts/check.sh --full` also runs the functional layers, then the project's functional entry.

| Component | Layer | Folder | Command |
| --- | --- | --- | --- |
| csharp | unit | `Resonance.Tests` | `dotnet test Resonance.Tests/Resonance.Tests.csproj -c Release --no-build` |
| csharp | integration | not applicable | not applicable |
| csharp | functional | not applicable | not applicable |

- layer: csharp | unit | Resonance.Tests | dotnet test Resonance.Tests/Resonance.Tests.csproj -c Release --no-build
