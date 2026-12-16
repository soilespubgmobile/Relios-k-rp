#!/usr/bin/env bash
# Programın BÜTÜN C# kodunu (WPF penceresi dahil) .NET Framework 4.8 + WPF tanımlarına karşı derler: yazım ve tür hataları GitHub
# beklenmeden burada görülür. Exe üretmez, XAML'i denetlemez, programı çalıştırmaz.
#   bash yerel/tip-denetimi.sh <app klasörü> <ad alanı> [çalışma klasörü]
#   ör. bash yerel/tip-denetimi.sh app/ReliosKirp ReliosKirp        bash yerel/tip-denetimi.sh app/ReliosAra ReliosAra
# İlk çalıştırmada tanımları kurar (~1 dk): .NET 4.8 yüzeyi Ubuntu'nun mono-devel paketinden (kurulmadan açılır), WPF yüzeyi Microsoft'un
# resmî dotnet/wpf deposundaki "ref" kaynaklarından. Gereken: dotnet-sdk-10.0 (apt-get install -y dotnet-sdk-10.0).
set -euo pipefail
APP="$(cd "${1:?app klasoru}" && pwd)"; AD="${2:?ad alani}"; N="${3:-/home/claude/calisma}/net48"
mkdir -p "$N"; N="$(cd "$N" && pwd)"; API="$N/mono/usr/lib/mono/4.8-api"
CSC="dotnet exec $(ls -d /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll | tail -1)"
if [ ! -d "$API" ]; then
  mkdir -p "$N/paket" "$N/mono"; ( cd "$N/paket" && apt-get download mono-devel >/dev/null 2>&1 ); dpkg-deb -x "$N"/paket/mono-devel_*.deb "$N/mono"
fi
REF=""; for d in mscorlib System System.Core System.Xml System.Xml.Linq System.Drawing System.Windows.Forms System.Security Accessibility \
  System.Configuration System.Data System.IO.Compression System.IO.Compression.FileSystem Microsoft.CSharp; do
  if [ -f "$API/$d.dll" ]; then REF="$REF -r:$API/$d.dll"; fi; done
if [ ! -f "$N/WpfBasvuru48.dll" ]; then
  if [ ! -d "$N/wpf" ]; then
    git -c advice.detachedHead=false clone --quiet --depth 1 --filter=blob:none --sparse --branch v10.0.9 https://github.com/dotnet/wpf.git "$N/wpf"
    git -C "$N/wpf" sparse-checkout set --no-cone '/src/Microsoft.DotNet.Wpf/src/*/ref/*' '/src/Microsoft.DotNet.Wpf/src/UIAutomation/*/ref/*'
  fi
  cat > "$N/Ek48.cs" <<'EK'
// Programların kullanmadığı ya da 4.8'de başka kitaplıkta duran türler (yalnızca tanımlar derlensin diye).
namespace System.IO { public class FileFormatException : System.FormatException { } }
namespace System.IO.Packaging { public abstract class Package : System.IDisposable { public void Dispose(){} } public enum CompressionOption { NotCompressed=-1, Normal=0, Maximum=1, Fast=2, SuperFast=3 } public class PackageRelationshipSelector {} public abstract class PackageProperties {} public enum EncryptionOption { None, RightsManagement } public abstract class PackagePart {} }
namespace System.Security.Cryptography.Xml { public class Signature {} public class Reference {} public class DataObject {} }
namespace System.Xaml.Permissions { public class XamlAccessLevel {} }
namespace System.Diagnostics.CodeAnalysis { public sealed class NotNullWhenAttribute : Attribute { public NotNullWhenAttribute(bool b){} } public sealed class MaybeNullWhenAttribute : Attribute { public MaybeNullWhenAttribute(bool b){} } public sealed class ExperimentalAttribute : Attribute { public ExperimentalAttribute(string s){} public string UrlFormat { get; set; } public string Message { get; set; } } }
namespace System.Reflection.Metadata { public sealed class MetadataUpdateHandlerAttribute : Attribute { public MetadataUpdateHandlerAttribute(Type t){} } public sealed class TypeName {} }
EK
  S="$N/wpf/src/Microsoft.DotNet.Wpf/src"
  $CSC -nologo -target:library -nostdlib -noconfig -unsafe -langversion:latest -nowarn:WPF0001 -warn:0 -out:"$N/WpfBasvuru48.dll" $REF \
    "$S"/WindowsBase/ref/*.cs "$S"/System.Xaml/ref/*.cs "$S"/PresentationCore/ref/*.cs "$S"/PresentationFramework/ref/*.cs \
    "$S"/System.Windows.Input.Manipulations/ref/*.cs "$S"/UIAutomation/UIAutomationTypes/ref/*.cs "$S"/UIAutomation/UIAutomationProvider/ref/*.cs \
    "$S"/System.Printing/ref/System.Printing.cs "$S"/ReachFramework/ref/*.cs "$N/Ek48.cs"
fi
C="$N/cikti-$AD"; mkdir -p "$C"
# Tema.xaml'in derlemede üretilen yarısının yerine.
printf 'namespace %s\n{\n    public partial class Tema : System.Windows.ResourceDictionary { void InitializeComponent() { } }\n}\n' "$AD" > "$C/TemaStub.cs"
mapfile -t KAYNAK < <(find "$APP" -name '*.cs' -not -path '*/obj/*' -not -path '*/bin/*')
$CSC -nologo -target:winexe -nostdlib -noconfig -langversion:latest -nullable:enable -platform:x64 -nowarn:CS1591,CA1416,CS8618,CS1701,CS1702 \
  -out:"$C/deneme.exe" $REF -r:"$N/WpfBasvuru48.dll" "${KAYNAK[@]}" "$C/TemaStub.cs"
echo "OK | tip denetimi geçti: $AD (${#KAYNAK[@]} dosya)"
