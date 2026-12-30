#!/usr/bin/env bash
# Checks of the repository, the CI's: one section per component.
#
#   scripts/check.sh            reachable target systems (WSL on Windows)
#   scripts/check.sh --host     current system if it is a target, otherwise the
#                               WSL copy on Windows (pre-push hook, CI)
#   scripts/check.sh --full     adds the functional steps (can be combined with
#                               --host, in any order)
#   scripts/check.sh --clean    empties the verification caches (alone)
#
# Variables read:
#   IZANAGI_COVERAGE=1     the test steps measure coverage, and the end prints
#                          the rate per component (also in $GITHUB_STEP_SUMMARY
#                          when it is set)
#   IZANAGI_BROWSER=no     the functional steps that use Playwright are
#                          skipped (CI systems without a browser)
#
# Exits with an error at the first failure.
set -euo pipefail

cd "$(dirname "$0")/.."

# Systems to check. On Windows, `linux` means: in WSL.
targets="linux,windows"
wsl_cache='.cache/resonance-wsl'
main_branch='master'

case "$(uname -s)" in
  MINGW* | MSYS* | CYGWIN*) system=windows ;;
  Darwin*) system=macos ;;
  *) system=linux ;;
esac

host_only=false
full=false
clean=false
for argument in "$@"; do
  case "$argument" in
    --host) host_only=true ;;
    # `--complet`: the name of the option before Izanagi 0.10.
    --complet | --full) full=true ;;
    --clean) clean=true ;;
    *) bad_usage=true ;;
  esac
done
# `--clean` combines with nothing: neither with another option, nor with itself.
if [[ ${bad_usage:-false} == true ]] || { $clean && [[ $# -ne 1 ]]; }; then
  echo "usage: scripts/check.sh [--host] [--full] | --clean" >&2
  exit 2
fi
if $clean; then
  if [[ $system != windows ]]; then
    echo "nothing to clean"
  elif ! command -v wsl.exe >/dev/null; then
    echo "wsl: missing, nothing to clean"
  else
    # `--exec` does not expand $HOME: WSL's shell does it.
    wsl.exe --exec bash -c 'rm -rf "$HOME/$0"' "$wsl_cache"
    echo "WSL cache cleaned"
  fi
  exit 0
fi

# Looks for secrets in the branch's commits that are not on the main branch,
# with gitleaks and .gitleaks.toml. Does not depend on the system: runs once, on
# the workstation. Outside a git repository, as in the WSL copy, the step is skipped.
verify_secrets() {
  local range=""
  if ! git rev-parse --git-dir >/dev/null 2>&1; then
    echo "-- secrets: no git repository, skipped"
    return 0
  fi
  if ! command -v gitleaks >/dev/null; then
    # Install commands checked on 2026-12-02: macOS, https://github.com/gitleaks/gitleaks#installing ;
    # Windows, winget package gitleaks.gitleaks (the id of the package installed on the author's machine).
    # Linux: no package common to every distribution, so the release page.
    local install
    case "$(uname -s)" in
      MINGW* | MSYS* | CYGWIN*) install="winget install gitleaks.gitleaks" ;;
      Darwin*) install="brew install gitleaks" ;;
      *) install="download the binary from https://github.com/gitleaks/gitleaks/releases and put it on the PATH" ;;
    esac
    echo "-- secrets: gitleaks missing, install it: $install" >&2
    return 1
  fi
  if git rev-parse -q --verify "refs/heads/$main_branch" >/dev/null; then
    range="$main_branch..HEAD"
  elif git rev-parse -q --verify "refs/remotes/origin/$main_branch" >/dev/null; then
    range="origin/$main_branch..HEAD"
  fi
  if [[ -n $range ]]; then
    echo "-- secrets: $range"
    gitleaks git --redact --no-banner --log-opts="$range" .
  else
    echo "-- secrets: main branch not found, scanning the whole history"
    gitleaks git --redact --no-banner .
  fi
}

# --- component csharp (csharp) ---
verify_csharp() {
  (
    cd "."
    # Core et ses tests seulement : l'appli MAUI demande ses workloads (build Windows dans tests.yml).
    echo "-- csharp: install"
    dotnet restore Resonance.Tests/Resonance.Tests.csproj
    echo "-- csharp: format"
    dotnet format Resonance.Core/Resonance.Core.csproj --verify-no-changes --no-restore
    dotnet format Resonance.Tests/Resonance.Tests.csproj --verify-no-changes --no-restore
    echo "-- csharp: lint"
    dotnet build Resonance.Tests/Resonance.Tests.csproj -c Release -warnaserror --no-restore
    echo "-- csharp: unit"
    dotnet test Resonance.Tests/Resonance.Tests.csproj -c Release --no-build
  )
}

verify_all() {
  verify_csharp
}

# Steps of the `--full` option, after those of `verify_all`. The calls come from
# the components' `verify_<id>_functional` functions and from
# `verify_project_functional`, when the project has one.
verify_all_full() {
  :
}

# Coverage, with IZANAGI_COVERAGE=1 (the CI's `coverage` job). The test steps
# measure; `prepare_coverage` clears the earlier measurements, and
# `summarize_coverage` prints each component's rate at the end.
prepare_coverage() {
  :
}

# component_coverage <name> <stack> <path> <command>...: a component's summary,
# in Markdown.
component_coverage() {
  local name="$1" stack="$2" path="$3"
  shift 3
  printf '\n### %s (%s)\n\n```text\n' "$name" "$stack"
  (cd "$path" && "$@")
  printf '```\n'
}

summarize_coverage() {
  component_coverage csharp csharp "." echo "no coverage measurement for csharp"
}

# Writes the summary to the output, and to the GitHub job summary when
# GITHUB_STEP_SUMMARY is set.
write_coverage() {
  local summary
  summary="$(echo "## Test coverage"; "$@")"
  printf '%s\n' "$summary"
  if [[ -n ${GITHUB_STEP_SUMMARY:-} ]]; then
    printf '%s\n' "$summary" >>"$GITHUB_STEP_SUMMARY"
  fi
}

# Copies the repository into WSL, outside /mnt/c where I/O is slow, and runs
# `check.sh --host` there. The copy holds the tracked files and the untracked
# files that are not ignored. The installed dependencies (node_modules, .venv,
# target) stay in the cache from one run to the next: only the files of the
# previous list (`.izanagi-files`) that left the repository are deleted.
# NUL-separated list of the files to copy: tracked and untracked not ignored,
# without the tracked files deleted from disk but not yet removed from the index.
list_files() {
  local f
  git ls-files -z --cached --others --exclude-standard |
    while IFS= read -r -d '' f; do
      if [[ -e $f || -L $f ]]; then printf '%s\0' "$f"; fi
    done
}

verify_wsl() {
  # Options passed to the copy: `--host`, plus `--full` if requested.
  local wsl_options=()
  if $full; then wsl_options+=(--full); fi
  if ! command -v wsl.exe >/dev/null; then
    echo "wsl: missing, step skipped"
    return 0
  fi
  echo "== wsl: copy to ~/$wsl_cache"
  staging=$(mktemp -d)
  trap 'rm -rf "$staging"' EXIT
  list_files >"$staging/.izanagi-files.new"
  # `--exec` passes the arguments as they are, without the default shell;
  # `bash -l` loads the PATH of rustup, node and uv.
  tar --null --ignore-failed-read -T "$staging/.izanagi-files.new" -cf - -C "$staging" .izanagi-files.new |
    wsl.exe --exec bash -lc '
      set -euo pipefail
      dest="$HOME/${0:?}"
      mkdir -p "$dest"
      cd "$dest"
      tar -xf -
      if [[ -f .izanagi-files ]]; then
        comm -z -23 <(sort -z .izanagi-files) <(sort -z .izanagi-files.new) |
          while IFS= read -r -d "" f; do rm -f -- "$f"; done
      fi
      mv .izanagi-files.new .izanagi-files
      # WSL adds the Windows folders (/mnt/c/...) to the PATH. A tool missing
      # from Linux would be taken from Windows there: npm would install Windows
      # binaries in the copy. Without these folders, it is plainly missing.
      linux_only=""
      IFS=: read -ra folders <<<"$PATH"
      for d in "${folders[@]}"; do
        [[ $d == /mnt/* ]] || linux_only+="${linux_only:+:}$d"
      done
      export PATH="$linux_only"
      # nvm loads in .bashrc, after the guard against non-interactive shells:
      # `bash -l` does not see it. nvm.sh does not cope well with `set -eu`.
      if [[ -s $HOME/.nvm/nvm.sh ]]; then
        set +eu
        . "$HOME/.nvm/nvm.sh"
        set -eu
      fi
      exec bash scripts/check.sh --host "$@"
    ' "$wsl_cache" ${wsl_options[@]+"${wsl_options[@]}"}
}

# The script only checks the current system if it is a target. On Windows,
# `linux` in the targets has the WSL copy checked: always without an argument,
# and with `--host` when Windows is not a target.
host_target=false
[[ ",$targets," == *",$system,"* ]] && host_target=true
wsl_target=false
[[ $system == windows && ",$targets," == *,linux,* ]] && wsl_target=true

coverage=false
[[ ${IZANAGI_COVERAGE:-} == 1 ]] && coverage=true

verify_secrets

if $host_target; then
  echo "== $system"
  if $coverage; then prepare_coverage; fi
  verify_all
  if $full; then
    verify_all_full
    echo "$system: all passed (full)"
  else
    echo "$system: all passed"
  fi
  if $coverage; then write_coverage summarize_coverage; fi
elif ! $host_only || ! $wsl_target; then
  echo "$system: not a target, skipped"
  if $coverage; then write_coverage echo "$system: not a target, nothing measured"; fi
fi

if $wsl_target && { ! $host_only || ! $host_target; }; then
  verify_wsl
fi
