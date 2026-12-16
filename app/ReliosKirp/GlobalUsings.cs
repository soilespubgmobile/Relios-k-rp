global using System;
global using System.Collections.Generic;
global using System.Globalization;
global using System.IO;
global using System.Linq;
global using System.Text;
global using System.Threading;
global using System.Threading.Tasks;

// Programın Windows'tan çağırdığı kitaplıklar yalnızca System32'den yüklenir; programın durduğu klasörde ya da PATH'te
// aynı adlı bir dosya olsa da ona bakılmaz.
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
