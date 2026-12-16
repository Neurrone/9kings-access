#if DEBUG && IL2CPP
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.CodeAnalysis.Scripting.Hosting;

namespace NineKingsAccess.Dev
{
    /// <summary>
    /// The dev server's REPL on IL2CPP. BepInEx 6 runs plugins on .NET 6, where Mono.CSharp cannot emit
    /// (it needs AppDomain.DefineDynamicAssembly), so this one is Roslyn scripting. The contract matches
    /// the Mono evaluator: state persists across calls until <see cref="Reset"/>, the last statement
    /// may be an expression whose value is returned, and compile errors and exceptions come back as
    /// text. Roslyn's DLLs sit in the plugin's dev folder; the host loads them only in a Debug install.
    ///
    /// MUST be used from the Unity main thread. Game objects are Il2CppInterop wrappers here: a
    /// private field is a public property, a game list is an Il2CppSystem list.
    /// </summary>
    public sealed class CSharpEvaluator
    {
        private ScriptState<object> _state;
        private ScriptOptions _options;
        private InteractiveAssemblyLoader _loader;

        /// <summary>Drop the session so the next Eval binds against the new module generation.</summary>
        public void Reset()
        {
            _state = null;
            _options = null;
            _loader = null;
        }

        private void Initialize()
        {
            _loader = new InteractiveAssemblyLoader();
            var references = new List<MetadataReference>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // The runtime's own assemblies, so references from the interop assemblies to System.Runtime
            // and friends resolve.
            if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
                foreach (string path in tpa.Split(Path.PathSeparator))
                    if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && IsManaged(path) && seen.Add(Path.GetFileNameWithoutExtension(path)))
                        TryAdd(references, () => MetadataReference.CreateFromFile(path));

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.IsDynamic) continue;
                string name = asm.GetName().Name;
                if (string.IsNullOrEmpty(name)) continue;
                // Old module generations stay loaded under other names and carry the same types; only
                // the current one is referenced, from its bytes since it has no file.
                if (name.StartsWith("NineKingsAccess.Module", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrEmpty(asm.Location) || !seen.Add(name)) continue;
                _loader.RegisterDependency(asm);
                TryAdd(references, () => MetadataReference.CreateFromFile(asm.Location));
            }

            var module = Modularity.ModuleLoader.CurrentAssembly;
            var image = Modularity.ModuleLoader.CurrentImage;
            if (module != null && image != null)
            {
                _loader.RegisterDependency(module);
                TryAdd(references, () => MetadataReference.CreateFromImage(image));
            }

            _options = ScriptOptions.Default
                .WithReferences(references)
                .WithImports("System", "System.Linq", "System.Reflection", "System.Collections.Generic", "UnityEngine")
                .WithAllowUnsafe(true);
        }

        private static void TryAdd(List<MetadataReference> references, Func<MetadataReference> make)
        {
            try { references.Add(make()); }
            catch { /* unreadable: skip it */ }
        }

        /// <summary>The runtime's list holds native DLLs too, and Roslyn rejects those only when it compiles.</summary>
        private static bool IsManaged(string path)
        {
            try { AssemblyName.GetAssemblyName(path); return true; }
            catch { return false; }
        }

        private static bool EndsInExpression(string code)
        {
            var options = new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(kind: SourceCodeKind.Script);
            var root = Microsoft.CodeAnalysis.CSharp.SyntaxFactory.ParseCompilationUnit(code, options: options);
            return root.Members.LastOrDefault() is Microsoft.CodeAnalysis.CSharp.Syntax.GlobalStatementSyntax g
                && g.Statement is Microsoft.CodeAnalysis.CSharp.Syntax.ExpressionStatementSyntax e
                && e.SemicolonToken.IsMissing;
        }

        /// <summary>Compile and run <paramref name="code"/>; return output and the result or errors.</summary>
        public string Eval(string code)
        {
            if (_options == null) Initialize();

            var output = new StringWriter();
            TextWriter origOut = Console.Out;
            TextWriter origErr = Console.Error;
            string diagnostics = null;
            Exception thrown = null;
            object value = null;
            bool hasValue = false;

            Console.SetOut(output);
            Console.SetError(output);
            try
            {
                ScriptState<object> next = _state == null
                    ? CSharpScript.Create(code, _options, null, _loader).RunAsync(null, _ => true).GetAwaiter().GetResult()
                    : _state.ContinueWithAsync(code, _options, _ => true).GetAwaiter().GetResult();
                if (next.Exception != null) thrown = next.Exception;
                else
                {
                    _state = next;
                    // Only a trailing expression without a semicolon has a value.
                    hasValue = EndsInExpression(next.Script.Code);
                    value = next.ReturnValue;
                }
            }
            catch (CompilationErrorException e)
            {
                diagnostics = string.Join("\n", e.Diagnostics.Select(d => d.ToString()));
            }
            catch (Exception e)
            {
                thrown = e;
            }
            finally
            {
                Console.SetOut(origOut);
                Console.SetError(origErr);
            }

            var sb = new StringBuilder();
            string captured = output.ToString();
            if (captured.Length > 0)
            {
                sb.Append(captured);
                if (!captured.EndsWith("\n")) sb.Append('\n');
            }
            if (!string.IsNullOrEmpty(diagnostics)) sb.Append("[compile] ").Append(diagnostics).Append('\n');
            if (thrown != null) sb.Append("[exception] ").Append(thrown).Append('\n');
            if (hasValue) sb.Append("=> ").Append(value == null ? "null" : value.ToString()).Append('\n');
            if (sb.Length == 0) sb.Append("(ok)\n");
            return sb.ToString();
        }
    }
}
#endif
