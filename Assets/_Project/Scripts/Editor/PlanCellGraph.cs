using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Game.Editor
{
    /// <summary>
    /// Writes an object of the balance model to a stream and reads it back, field by field, so the plan search can run
    /// outside the editor on exactly the editor's input (ruling 256). No type is named here: a new field of the model is
    /// carried without a change. Both sides must be built from the same sources; a shared object stays shared.
    /// </summary>
    public static class PlanCellGraph
    {
        private const byte Null = 0;
        private const byte Known = 1;
        private const byte New = 2;
        private const byte NewOfOtherType = 3;
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static void Write<T>(Stream stream, T root)
        {
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                Write(writer, root, typeof(T), new Dictionary<object, int>(ByReference.Instance));
            }
        }

        /// <summary>Reads what <see cref="Write{T}"/> wrote; <paramref name="models"/> is an assembly that holds the model's types.</summary>
        public static T Read<T>(Stream stream, Assembly models)
        {
            using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                return (T)Read(reader, typeof(T), new List<object>(), models);
            }
        }

        private static void Write(BinaryWriter writer, object value, Type declared, Dictionary<object, int> seen)
        {
            Type nullable = Nullable.GetUnderlyingType(declared);
            if (nullable != null)
            {
                writer.Write(value != null);
                if (value != null)
                {
                    Write(writer, value, nullable, seen);
                }

                return;
            }

            if (declared.IsEnum)
            {
                writer.Write(Convert.ToInt64(value));
                return;
            }

            if (declared.IsPrimitive)
            {
                WritePrimitive(writer, value);
                return;
            }

            if (declared.IsValueType)
            {
                WriteFields(writer, value, declared, seen);
                return;
            }

            if (value == null)
            {
                writer.Write(Null);
                return;
            }

            if (seen.TryGetValue(value, out int id))
            {
                writer.Write(Known);
                writer.Write(id);
                return;
            }

            Type type = value.GetType();
            writer.Write(type == declared ? New : NewOfOtherType);
            if (type != declared)
            {
                writer.Write(NameOf(type));
            }

            seen.Add(value, seen.Count);
            if (value is string text)
            {
                writer.Write(text);
            }
            else if (value is Array array)
            {
                writer.Write(array.Length);
                foreach (object item in array)
                {
                    Write(writer, item, type.GetElementType(), seen);
                }
            }
            else if (IsCollection(type, out Type[] items))
            {
                var all = (IEnumerable)value;
                int count = 0;
                foreach (object _ in all)
                {
                    count++;
                }

                writer.Write(count);
                foreach (object item in all)
                {
                    if (items.Length == 2)
                    {
                        Type pair = item.GetType();
                        Write(writer, pair.GetProperty("Key").GetValue(item), items[0], seen);
                        Write(writer, pair.GetProperty("Value").GetValue(item), items[1], seen);
                    }
                    else
                    {
                        Write(writer, item, items[0], seen);
                    }
                }
            }
            else
            {
                if (typeof(Delegate).IsAssignableFrom(type))
                {
                    throw new NotSupportedException("a delegate is no data: " + type);
                }

                WriteFields(writer, value, type, seen);
            }
        }

        private static object Read(BinaryReader reader, Type declared, List<object> seen, Assembly models)
        {
            Type nullable = Nullable.GetUnderlyingType(declared);
            if (nullable != null)
            {
                return reader.ReadBoolean() ? Read(reader, nullable, seen, models) : null;
            }

            if (declared.IsEnum)
            {
                return Enum.ToObject(declared, reader.ReadInt64());
            }

            if (declared.IsPrimitive)
            {
                return ReadPrimitive(reader, declared);
            }

            if (declared.IsValueType)
            {
                object boxed = RuntimeHelpers.GetUninitializedObject(declared);
                ReadFields(reader, boxed, declared, seen, models);
                return boxed;
            }

            byte kind = reader.ReadByte();
            if (kind == Null)
            {
                return null;
            }

            if (kind == Known)
            {
                return seen[reader.ReadInt32()];
            }

            Type type = kind == New ? declared : TypeOf(reader.ReadString(), models);
            int id = seen.Count;
            seen.Add(null);
            if (type == typeof(string))
            {
                string text = reader.ReadString();
                seen[id] = text;
                return text;
            }

            if (type.IsArray)
            {
                Array array = Array.CreateInstance(type.GetElementType(), reader.ReadInt32());
                seen[id] = array;
                for (int i = 0; i < array.Length; i++)
                {
                    array.SetValue(Read(reader, type.GetElementType(), seen, models), i);
                }

                return array;
            }

            if (IsCollection(type, out Type[] items))
            {
                object collection = Activator.CreateInstance(type);
                seen[id] = collection;
                MethodInfo add = type.GetMethod("Add", items);
                int count = reader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var arguments = new object[items.Length];
                    for (int a = 0; a < items.Length; a++)
                    {
                        arguments[a] = Read(reader, items[a], seen, models);
                    }

                    add.Invoke(collection, arguments);
                }

                return collection;
            }

            object instance = RuntimeHelpers.GetUninitializedObject(type);
            seen[id] = instance;
            ReadFields(reader, instance, type, seen, models);
            return instance;
        }

        private static void WriteFields(BinaryWriter writer, object value, Type type, Dictionary<object, int> seen)
        {
            foreach (FieldInfo field in FieldsOf(type))
            {
                Write(writer, field.GetValue(value), field.FieldType, seen);
            }
        }

        private static void ReadFields(BinaryReader reader, object target, Type type, List<object> seen, Assembly models)
        {
            foreach (FieldInfo field in FieldsOf(type))
            {
                field.SetValue(target, Read(reader, field.FieldType, seen, models));
            }
        }

        // Shared by the search's threads, each of which reads its own copy of a cell.
        private static readonly ConcurrentDictionary<Type, FieldInfo[]> Fields = new ConcurrentDictionary<Type, FieldInfo[]>();

        // By name: two compilers need not keep the same order.
        private static FieldInfo[] FieldsOf(Type type)
        {
            if (!Fields.TryGetValue(type, out FieldInfo[] fields))
            {
                var all = new List<FieldInfo>();
                for (Type t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
                {
                    all.AddRange(t.GetFields(Own));
                }

                all.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                Fields[type] = fields = all.ToArray();
            }

            return fields;
        }

        private static bool IsCollection(Type type, out Type[] items)
        {
            Type open = type.IsGenericType ? type.GetGenericTypeDefinition() : null;
            bool collection = open == typeof(List<>) || open == typeof(HashSet<>) || open == typeof(Dictionary<,>);
            items = collection ? type.GetGenericArguments() : null;
            return collection;
        }

        // Only a field declared as an interface or a base needs a name: a list, an array or a type of the model.
        private static string NameOf(Type type) =>
            type.IsArray ? "[" + NameOf(type.GetElementType())
            : type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? "<" + NameOf(type.GetGenericArguments()[0])
            : type.FullName;

        private static Type TypeOf(string name, Assembly models) =>
            name[0] == '[' ? TypeOf(name.Substring(1), models).MakeArrayType()
            : name[0] == '<' ? typeof(List<>).MakeGenericType(TypeOf(name.Substring(1), models))
            : models.GetType(name) ?? Type.GetType(name, true);

        private static void WritePrimitive(BinaryWriter writer, object value)
        {
            switch (value)
            {
                case bool flag:
                    writer.Write(flag);
                    break;
                case float number:
                    writer.Write(number);
                    break;
                case double number:
                    writer.Write(number);
                    break;
                default:
                    writer.Write(Convert.ToInt64(value));
                    break;
            }
        }

        private static object ReadPrimitive(BinaryReader reader, Type type) =>
            type == typeof(bool) ? reader.ReadBoolean()
            : type == typeof(float) ? reader.ReadSingle()
            : type == typeof(double) ? reader.ReadDouble()
            : Convert.ChangeType(reader.ReadInt64(), type);

        private sealed class ByReference : IEqualityComparer<object>
        {
            public static readonly ByReference Instance = new ByReference();

            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);

            int IEqualityComparer<object>.GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
        }
    }
}
