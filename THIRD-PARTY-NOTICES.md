# Third-Party Notices

This mod redistributes the third-party components listed below, each under its own license.
Those licenses govern only the corresponding component.

---

## Loadstar

Native speech and audio library (`libloadstar.dylib` on the Mac, `loadstar.dll` on Windows), built
from Loadstar source with a change that loads every Prism plugin under
`~/Library/Application Support/*/prism/` on the Mac. The C# bindings in
`src/Audio/Loadstar/` are vendored from its `bindings/csharp`.

- Source: https://github.com/bradjrenshaw/loadstar
- License: **MIT.**

---

## Prism

Native screen-reader / TTS abstraction library (`libprism.dylib` on the Mac, `prism.dll` on
Windows: the v0.18.3 release build), used for speech output.

- Copyright © the Prism authors.
- Source: https://github.com/ethindp/prism
- License: **Mozilla Public License 2.0 (MPL-2.0)** — https://mozilla.org/MPL/2.0/

`libprism.dylib` and `prism.dll` are redistributed unmodified. Under the MPL-2.0, the corresponding source
code is available from the repository linked above. Prism in turn incorporates:

- **simdutf** — Apache-2.0
- **NVDA Controller Client** RPC definitions (and generated stubs) — originally
  LGPL-2.1, relicensed to MPL-2.0 by the Prism project with permission
- **SAPI bridge** and the `range_convert` helpers — credited to the
  [NVGT](https://github.com/samtupy/nvgt) project

Full license texts for Prism and its bundled components are in the `LICENSES/`
directory of the Prism repository.

---

## BepInEx and UnityDoorstop

Mod loader, redistributed unmodified as the release zip `BepInEx_macos_universal_5.4.23.6.zip`
(BepInEx 5 with UnityDoorstop's `libdoorstop.dylib`).

- Source: https://github.com/BepInEx/BepInEx and https://github.com/NeighTools/UnityDoorstop
- License: **LGPL-2.1** (BepInEx), **LGPL-2.1** (UnityDoorstop). HarmonyX, MonoMod and Mono.Cecil
  inside it are MIT.

For Windows, the bleeding-edge release zip `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793.zip`
(build 793, commit dbc82f0, from https://builds.bepinex.dev/projects/bepinex_be), also unmodified:
BepInEx 6 for IL2CPP with UnityDoorstop's `winhttp.dll`. Besides the above it includes, among others,
Il2CppInterop (LGPL-3.0, https://github.com/BepInEx/Il2CppInterop), Cpp2IL and LibCpp2IL (MIT),
AsmResolver (MIT), Iced (MIT), Dobby (Apache-2.0), and the .NET 6 runtime (MIT, Microsoft).

---

## Roslyn

The C# compiler and scripting API (`Microsoft.CodeAnalysis*.dll`, version 4.4.0, from NuGet). On
Windows it takes Mono.CSharp's place in the optional DEBUG-only dev server. It is installed only
with a Debug build and is not in this repository.

- Copyright © .NET Foundation and Contributors.
- Source: https://github.com/dotnet/roslyn
- License: **MIT.**

---

## Mono.CSharp

C# compiler-as-a-service (`Mono.CSharp.dll`). Used **only** by the optional DEBUG-only
in-process dev server; it is not part of a release build, but it is included in
this repository.

- Copyright © Microsoft Corporation, Xamarin Inc., and the Mono project contributors.
- Source: https://github.com/mono/mono
- License: **MIT/X11.**

```
Permission is hereby granted, free of charge, to any person obtaining a copy of this
software and associated documentation files (the "Software"), to deal in the Software
without restriction, including without limitation the rights to use, copy, modify,
merge, publish, distribute, sublicense, and/or sell copies of the Software, and to
permit persons to whom the Software is furnished to do so, subject to the following
conditions:

The above copyright notice and this permission notice shall be included in all copies
or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED,
INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A
PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF
CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE
OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```
