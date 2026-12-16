using System;
using System.Collections.Generic;
#if IL2CPP
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
#endif

namespace NineKingsAccess
{
    /// <summary>
    /// The few things that must be written differently for the game's two runtimes: Mono on the Mac,
    /// IL2CPP through Il2CppInterop on Windows. Each helper is the plain C# operation on the Mac and the
    /// IL2CPP-correct one on Windows, so screens call one name. See "IL2CPP" in CLAUDE.md.
    /// </summary>
    internal static class Interop
    {
        /// <summary>
        /// <c>obj as T</c> for a game or Unity object. On IL2CPP a wrapper's C# type is the type it was
        /// fetched as, not the object's real class (a control fetched as <c>Selectable</c> is never
        /// <c>is Button</c>), so the test asks IL2CPP about the real class and rewraps.
        /// </summary>
        public static T As<T>(this object obj) where T : class
        {
#if IL2CPP
            if (obj == null) return null;
            if (obj is T same) return same;
            if (!(obj is Il2CppObjectBase wrapper) || !typeof(Il2CppObjectBase).IsAssignableFrom(typeof(T))) return null;
            IntPtr pointer = wrapper.Pointer;
            IntPtr target = Il2CppClassPointerStore<T>.NativeClassPtr;
            if (pointer == IntPtr.Zero || target == IntPtr.Zero) return null;
            if (!IL2CPP.il2cpp_class_is_assignable_from(target, IL2CPP.il2cpp_object_get_class(pointer))) return null;
            return Il2CppInterop.Runtime.Runtime.Il2CppObjectPool.Get<T>(pointer);
#else
            return obj as T;
#endif
        }

        /// <summary><c>obj is T</c> for a game or Unity object; see <see cref="As{T}"/>.</summary>
        public static bool Is<T>(this object obj) where T : class => obj.As<T>() != null;

        /// <summary><c>go.GetComponent&lt;T&gt;()</c>, null for a null object. Write <c>panel.Q("name").Get&lt;T&gt;()</c>
        /// rather than the game's <c>panel.Q&lt;T&gt;("name")</c>: IL2CPP has no build of that generic method
        /// for most T, and the interop cannot call it.</summary>
        public static T Get<T>(this UnityEngine.GameObject go) where T : UnityEngine.Component
            => go != null ? go.GetComponent<T>() : null;

        /// <summary>A transform's children, in order. Use it instead of <c>foreach (Transform c in t)</c>:
        /// on IL2CPP that enumerator yields untyped objects and the cast to Transform throws.</summary>
        public static IEnumerable<UnityEngine.Transform> Children(this UnityEngine.Transform transform)
        {
            if (transform == null) yield break;
            for (int i = 0; i < transform.childCount; i++) yield return transform.GetChild(i);
        }

#if IL2CPP
        /// <summary>A copy of a game list as a managed list, for LINQ and the mod's own helpers.
        /// The game's lists are IL2CPP lists, which are not <c>IEnumerable&lt;T&gt;</c>.</summary>
        public static List<T> ToManaged<T>(this Il2CppSystem.Collections.Generic.List<T> list)
        {
            if (list == null) return null;
            var copy = new List<T>(list.Count);
            for (int i = 0; i < list.Count; i++) copy.Add(list[i]);
            return copy;
        }
#else
        /// <summary>The list itself on Mono. On IL2CPP, a managed copy of the game's IL2CPP list.</summary>
        public static List<T> ToManaged<T>(this List<T> list) => list;
#endif
    }
}
