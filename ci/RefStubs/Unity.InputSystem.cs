// Pure signature-only reference stub for headless CI compilation.
using System.Reflection;

[assembly: AssemblyVersion("1.14.2.0")]

namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl
    {
        public bool isPressed => default;
        public bool wasPressedThisFrame => default;
    }

    public class KeyControl : ButtonControl { }
}

namespace UnityEngine.InputSystem
{
    using Controls;

    public class Keyboard
    {
        public static Keyboard current => default;
        public KeyControl backspaceKey => default;
        public KeyControl deleteKey => default;
        public KeyControl eKey => default;
        public KeyControl f8Key => default;
        public KeyControl f9Key => default;
        public KeyControl insertKey => default;
        public KeyControl leftBracketKey => default;
        public KeyControl lKey => default;
        public KeyControl pKey => default;
        public KeyControl qKey => default;
        public KeyControl rightBracketKey => default;
    }
}
