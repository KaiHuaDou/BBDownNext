#if !NET11_0_OR_GREATER

using System;

// net10.0 的 BCL 未内置 closed 类型标记，编译器按特性名查找
namespace System.Runtime.CompilerServices;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
internal sealed class IsClosedTypeAttribute : Attribute;

#endif
