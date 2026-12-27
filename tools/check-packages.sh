#!/usr/bin/env bash
# Packs the editor's libraries, then builds and runs a program that has nothing but those packages.
# Usage: tools/check-packages.sh WORK_DIR [VERSION]
# WORK_DIR must be new or empty; the packages are left in WORK_DIR/feed.
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
version=${2:-0.0.0-check}
mkdir -p "$1"
work=$(cd "$1" && pwd)
[[ -z $(ls -A "$work") ]] || { echo "$work is not empty" >&2; exit 1; }

dotnet pack "$root/Majorsilence.WP.slnx" -c Release -p:UseLocalForms=false -p:Version="$version" -o "$work/feed"

forms=$(sed -n 's/.*Include="Majorsilence.Forms" Version="\([^"]*\)".*/\1/p' "$root/Directory.Packages.props")
# A package folder of its own, so that an earlier build of the same version is not used instead; what else is needed
# comes from the usual folder where it is already there.
usual=$(dotnet nuget locals global-packages --list | sed 's/^[^:]*: //')
export NUGET_PACKAGES="$work/packages"

mkdir "$work/app"
cd "$work/app"
echo '<Project />' > Directory.Build.props
echo '<Project />' > Directory.Build.targets
echo '<Project />' > Directory.Packages.props
cat > nuget.config <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="built" value="$work/feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="built"><package pattern="Majorsilence.WP.*" /><package pattern="Majorsilence.Wpd" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
  <fallbackPackageFolders><add key="usual" value="$usual" /></fallbackPackageFolders>
</configuration>
XML
cat > app.csproj <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Majorsilence.WP.Controls" Version="$version" />
    <PackageReference Include="Majorsilence.WP.Pdf" Version="$version" />
    <PackageReference Include="Majorsilence.Forms.Avalonia" Version="$forms" />
    <PackageReference Include="Majorsilence.Forms.Headless" Version="$forms" />
  </ItemGroup>
</Project>
XML
cat > Program.cs <<'CS'
using Majorsilence.Forms;
using Majorsilence.Forms.Headless;
using Majorsilence.WP.Controls;
using Majorsilence.WP.Document;
using Majorsilence.WP.Document.Formats;

static void Check(bool holds, string what)
{
    if (!holds) throw new InvalidOperationException("Failed: " + what);
}

HeadlessRenderer.Use();
var form = new Form { Width = 900, Height = 700, Text = "Editor" };
var editor = new DocumentView(WpDocument.FromText("world")) { Dock = DockStyle.Fill };
form.Controls.Add(editor);
form.Show();
editor.Focus();
HeadlessRenderer.TextInput(form, "Hello ");
Check(editor.Document.GetText() == "Hello world", "typing in the editor");
HeadlessRenderer.CapturePng(form, form.Width, form.Height);
Check(Wp6Format.Read(Wp6Format.Write(editor.Document)).GetText() == "Hello world", "WordPerfect 6 there and back");
Check(DocxFormat.Read(DocxFormat.Write(editor.Document)).GetText().TrimEnd() == "Hello world", "DOCX there and back");

// Only that it compiles: a program with its own Avalonia window puts the editor in it like this.
if (args.Length > 0) _ = editor.ToAvaloniaControl();
Console.WriteLine("The packages work.");
CS
# The editor's caret timer must not keep a finished check waiting.
timeout 300 dotnet run -c Release
