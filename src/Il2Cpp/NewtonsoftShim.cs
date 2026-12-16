#if IL2CPP
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

// The Windows build's stand-in for the few Newtonsoft.Json calls the mod makes (settings, looks,
// string tables). On IL2CPP the game's Newtonsoft.Json is an Il2CppInterop wrapper over the game's
// own copy, not a library managed code can use, so windows/module leaves it out of its references
// and these types, built on .NET 6's System.Text.Json, take the same names. Only what src/ uses is
// here: add to it when a file starts using more of Newtonsoft, and the Windows build will say so.
namespace Newtonsoft.Json
{
    public enum Formatting { None, Indented }

    public static class JsonConvert
    {
        public static T DeserializeObject<T>(string json)
        {
            var token = Linq.JToken.Parse(json);
            return token == null ? default : token.ToObject<T>();
        }

        public static string SerializeObject(object value, Formatting formatting)
        {
            var options = new JsonWriterOptions
            {
                Indented = formatting == Formatting.Indented,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, options)) Write(writer, value);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static void Write(Utf8JsonWriter w, object value)
        {
            switch (value)
            {
                case null: w.WriteNullValue(); break;
                case Linq.JToken token: token.WriteTo(w); break;
                case string s: w.WriteStringValue(s); break;
                case bool b: w.WriteBooleanValue(b); break;
                case int i: w.WriteNumberValue(i); break;
                case long l: w.WriteNumberValue(l); break;
                case float f: w.WriteNumberValue(f); break;
                case double d: w.WriteNumberValue(d); break;
                case Enum e: w.WriteStringValue(e.ToString()); break;
                case IDictionary dict:
                    w.WriteStartObject();
                    foreach (DictionaryEntry kv in dict)
                    {
                        w.WritePropertyName(Convert.ToString(kv.Key, CultureInfo.InvariantCulture));
                        Write(w, kv.Value);
                    }
                    w.WriteEndObject();
                    break;
                case IEnumerable list:
                    w.WriteStartArray();
                    foreach (var item in list) Write(w, item);
                    w.WriteEndArray();
                    break;
                default: w.WriteStringValue(Convert.ToString(value, CultureInfo.InvariantCulture)); break;
            }
        }
    }
}

namespace Newtonsoft.Json.Linq
{
    public enum JTokenType { None, Object, Array, Integer, Float, String, Boolean, Null }

    public abstract class JToken
    {
        public abstract JTokenType Type { get; }

        public virtual JToken this[string key] => throw new InvalidOperationException("Cannot index a " + Type + " by name.");

        public static JToken Parse(string json)
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            return From(doc.RootElement);
        }

        internal static JToken From(JsonElement e)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.Object:
                    var obj = new JObject();
                    foreach (var p in e.EnumerateObject()) obj.Set(p.Name, From(p.Value));
                    return obj;
                case JsonValueKind.Array:
                    var arr = new JArray();
                    foreach (var item in e.EnumerateArray()) arr.Add(From(item));
                    return arr;
                case JsonValueKind.String: return new JValue(JTokenType.String, e.GetString());
                case JsonValueKind.True: return new JValue(JTokenType.Boolean, true);
                case JsonValueKind.False: return new JValue(JTokenType.Boolean, false);
                case JsonValueKind.Number:
                    return e.TryGetInt64(out long l)
                        ? new JValue(JTokenType.Integer, l)
                        : new JValue(JTokenType.Float, e.GetDouble());
                default: return new JValue(JTokenType.Null, null);
            }
        }

        public T Value<T>() => (T)ConvertTo(typeof(T));

        public T ToObject<T>() => (T)ConvertTo(typeof(T));

        internal abstract void WriteTo(Utf8JsonWriter w);

        internal virtual object ConvertTo(Type type)
        {
            if (type.IsAssignableFrom(GetType())) return this;
            throw new InvalidCastException("Cannot convert a JSON " + Type + " to " + type.Name + ".");
        }

        /// <summary>As Newtonsoft: a string value is its text, anything else is its JSON.</summary>
        public override string ToString() => Newtonsoft.Json.JsonConvert.SerializeObject(this, Newtonsoft.Json.Formatting.Indented);
    }

    public sealed class JValue : JToken
    {
        private readonly JTokenType _type;
        public object Value { get; }

        internal JValue(JTokenType type, object value) { _type = type; Value = value; }

        public override JTokenType Type => _type;

        internal override object ConvertTo(Type type)
        {
            if (type.IsAssignableFrom(GetType())) return this;
            var target = Nullable.GetUnderlyingType(type) ?? type;
            if (Value == null)
            {
                if (!type.IsValueType || Nullable.GetUnderlyingType(type) != null) return null;
                throw new InvalidCastException("Cannot convert a JSON null to " + type.Name + ".");
            }
            if (target == typeof(string)) return Convert.ToString(Value, CultureInfo.InvariantCulture);
            return Convert.ChangeType(Value, target, CultureInfo.InvariantCulture);
        }

        internal override void WriteTo(Utf8JsonWriter w)
        {
            switch (Value)
            {
                case null: w.WriteNullValue(); break;
                case string s: w.WriteStringValue(s); break;
                case bool b: w.WriteBooleanValue(b); break;
                case long l: w.WriteNumberValue(l); break;
                case double d: w.WriteNumberValue(d); break;
            }
        }

        public override string ToString() => _type == JTokenType.String ? (string)Value
            : Value == null ? "" : Convert.ToString(Value, CultureInfo.InvariantCulture);
    }

    public sealed class JProperty
    {
        public string Name { get; }
        public JToken Value { get; }
        internal JProperty(string name, JToken value) { Name = name; Value = value; }
    }

    public sealed class JObject : JToken
    {
        private readonly List<JProperty> _properties = new List<JProperty>();

        public override JTokenType Type => JTokenType.Object;

        public new static JObject Parse(string json) => JToken.Parse(json) as JObject
            ?? throw new FormatException("The JSON is not an object.");

        internal void Set(string name, JToken value)
        {
            _properties.RemoveAll(p => p.Name == name);
            _properties.Add(new JProperty(name, value));
        }

        public IEnumerable<JProperty> Properties() => _properties;

        public override JToken this[string key] => _properties.FirstOrDefault(p => p.Name == key)?.Value;

        internal override object ConvertTo(Type type)
        {
            if (type.IsAssignableFrom(GetType())) return this;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>)
                && type.GetGenericArguments()[0] == typeof(string))
            {
                var valueType = type.GetGenericArguments()[1];
                var dict = (IDictionary)Activator.CreateInstance(type);
                foreach (var p in _properties) dict[p.Name] = p.Value == null ? null : p.Value.ConvertTo(valueType);
                return dict;
            }
            return base.ConvertTo(type);
        }

        internal override void WriteTo(Utf8JsonWriter w)
        {
            w.WriteStartObject();
            foreach (var p in _properties)
            {
                w.WritePropertyName(p.Name);
                if (p.Value == null) w.WriteNullValue(); else p.Value.WriteTo(w);
            }
            w.WriteEndObject();
        }
    }

    public sealed class JArray : JToken, IEnumerable<JToken>
    {
        private readonly List<JToken> _items = new List<JToken>();

        public override JTokenType Type => JTokenType.Array;

        internal void Add(JToken item) => _items.Add(item);

        public IEnumerator<JToken> GetEnumerator() => _items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        internal override object ConvertTo(Type type)
        {
            if (type.IsAssignableFrom(GetType())) return this;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var itemType = type.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(type);
                foreach (var item in _items) list.Add(item == null ? null : item.ConvertTo(itemType));
                return list;
            }
            return base.ConvertTo(type);
        }

        internal override void WriteTo(Utf8JsonWriter w)
        {
            w.WriteStartArray();
            foreach (var item in _items)
                if (item == null) w.WriteNullValue(); else item.WriteTo(w);
            w.WriteEndArray();
        }
    }
}
#endif
