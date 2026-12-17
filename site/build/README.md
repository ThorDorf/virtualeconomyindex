# Tailwind CSS build

The Web project runs the Tailwind CSS 4 standalone binary (no Node.js) before static web assets are resolved,
in the targets `DownloadTailwindBinary` and `BuildTailwindStyleSheet` of `VirtualEconomyIndex.Web.csproj`.

The binary is downloaded once to `site/.tools/tailwindcss/<version>/` (ignored by git) and checked against
`tailwind-checksums.txt`. A wrong hash deletes the file and fails the build with "Tailwind binary checksum mismatch".

## Change the version

1. Set `TailwindVersion` in `site/Directory.Build.props`.
2. Download `sha256sums.txt` from the release page
   `https://github.com/tailwindlabs/tailwindcss/releases/download/v<version>/sha256sums.txt`.
3. Replace the contents of `tailwind-checksums.txt` with its lines, as `<sha256>  <asset>` (remove the leading `./`).
4. Delete `site/.tools/tailwindcss/` and build; check the style sheet is produced.

Assets: `tailwindcss-linux-x64`, `-linux-arm64` (both also `-musl`, chosen when `/etc/alpine-release` exists),
`tailwindcss-macos-x64`, `-macos-arm64`, `tailwindcss-windows-x64.exe`. Override with `-p:TailwindAssetName=<asset>`.
Without `Styles/site.css` the style sheet step prints a message and is skipped.
