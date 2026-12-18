#!/usr/bin/env bash
# Writes the visual baselines of the style guide inside the pinned Playwright container image, so rendering is identical
# on every machine (docs/09-interface-design-system.md section 10.2; task DES-011).
#
# Usage: infrastructure/update-visual-baselines.sh [kebab-name]
#   With a kebab name (for example price-display) only site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines/<kebab-name>/
#   is rewritten; without one every component folder that has cases is rewritten. Needs Docker.
#
# The image tag is the Microsoft.Playwright version in site/Directory.Packages.props, so the browser in the image matches
# the package. The script copies site/ into the container (without bin/ and obj/, so the host build is untouched),
# builds the solution there, runs StyleGuideVisualTests with UPDATE_VISUAL_BASELINES=true and copies the written
# component folders back. The host NuGet package folder is mounted so packages are not downloaded again.
set -euo pipefail

componentName="${1:-}"
repositoryRoot="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
packagesFile="${repositoryRoot}/site/Directory.Packages.props"
baselinesRelativePath="site/tests/VirtualEconomyIndex.EndToEnd/Visual/Baselines"

if [[ -n "${componentName}" && ! "${componentName}" =~ ^[a-z]+(-[a-z0-9]+)*$ ]]; then
    echo "The component name must be a kebab name such as price-display; got '${componentName}'." >&2
    exit 2
fi

playwrightVersion="$(sed -n 's/.*<PackageVersion Include="Microsoft\.Playwright" Version="\([^"]*\)".*/\1/p' "${packagesFile}")"
if [[ -z "${playwrightVersion}" ]]; then
    echo "No Microsoft.Playwright version was found in ${packagesFile}." >&2
    exit 1
fi

containerImage="mcr.microsoft.com/playwright/dotnet:v${playwrightVersion}-noble"
packageFolder="${NUGET_PACKAGES:-${HOME}/.nuget/packages}"
mkdir -p "${packageFolder}"

echo "Image: ${containerImage}"
echo "Component: ${componentName:-every component}"

# Runs inside the container. Arguments: the component name (may be empty) and the baselines path below the repository.
# The single quotes are intended: the variables expand inside the container, not here.
# shellcheck disable=SC2016
containerScript='
set -euo pipefail
componentName="$1"
baselinesRelativePath="$2"
workFolder=/tmp/work
mkdir -p "${workFolder}" "${HOME}"
tar -C /repository --exclude=bin --exclude=obj --exclude=TestResults -cf - site | tar -C "${workFolder}" -xf -
cd "${workFolder}"

# Start from an empty baseline folder for what is being updated, so the result holds exactly the current cases.
if [[ -n "${componentName}" ]]; then
    rm -rf "${baselinesRelativePath:?}/${componentName}"
else
    rm -rf "${baselinesRelativePath:?}"
fi

dotnet build site/VirtualEconomyIndex.slnx
UPDATE_VISUAL_BASELINES=true VISUAL_TEST_COMPONENT="${componentName}" \
    dotnet test site/tests/VirtualEconomyIndex.EndToEnd --no-build --filter "FullyQualifiedName~StyleGuideVisualTests"

if [[ ! -d "${baselinesRelativePath}" ]]; then
    echo "No style guide case was found; no baseline was written."
    exit 0
fi

for writtenFolder in "${baselinesRelativePath}"/*/; do
    [[ -d "${writtenFolder}" ]] || continue
    folderName="$(basename "${writtenFolder}")"
    if [[ -n "${componentName}" && "${folderName}" != "${componentName}" ]]; then
        continue
    fi
    targetFolder="/repository/${baselinesRelativePath}/${folderName}"
    rm -rf "${targetFolder}"
    mkdir -p "${targetFolder}"
    cp "${writtenFolder}"*.png "${targetFolder}/"
    echo "Wrote $(find "${targetFolder}" -name "*.png" | wc -l) baselines to ${baselinesRelativePath}/${folderName}/"
done
'

docker run --rm \
    --user "$(id -u):$(id -g)" \
    --env HOME=/tmp/home \
    --env NUGET_PACKAGES=/nuget-packages \
    --env DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    --volume "${repositoryRoot}:/repository" \
    --volume "${packageFolder}:/nuget-packages" \
    "${containerImage}" \
    bash -c "${containerScript}" update-visual-baselines "${componentName}" "${baselinesRelativePath}"
