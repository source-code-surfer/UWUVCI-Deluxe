#!/usr/bin/env bash
# Build + test the cross-platform (macOS/Linux) subset of UWUVCI.
#
# Usage: ./build-macos.sh          build + run all tests
#        ./build-macos.sh build    build only
#        ./build-macos.sh test     run tests only (assumes build)

set -euo pipefail
cd "$(dirname "$0")"

# dotnet lives outside PATH in non-login shells on this Mac.
export PATH="/usr/local/share/dotnet:$PATH"

SOLUTION="UWUVCI.MacOS.slnx"

build() {
  echo "=== build $SOLUTION ==="
  dotnet build "$SOLUTION" "$@"
}

run_tests() {
  echo "=== Tests.Core ==="
  dotnet run --project Tests.Core/UWUVCI.RegressionTests.Core.csproj
  echo
  echo "=== Tests.Tools ==="
  dotnet run --project Tests.Tools/UWUVCI.Tools.Tests.csproj -- manifest/tool-manifest.json
}

case "${1:-all}" in
  build) build ;;
  test) run_tests ;;
  all|"")
    build
    echo
    run_tests
    ;;
  *)
    echo "usage: $0 [build|test|all]" >&2
    exit 1
    ;;
esac
