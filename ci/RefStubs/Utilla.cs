// Pure signature-only reference stub for headless CI compilation.
using System;
using System.Reflection;

[assembly: AssemblyVersion("1.0.0.0")]

namespace Utilla.Attributes
{
    [AttributeUsage(AttributeTargets.Class)]
    public class ModdedGamemodeAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class ModdedGamemodeJoinAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class ModdedGamemodeLeaveAttribute : Attribute { }
}

namespace Utilla
{
    public class Events
    {
        public class RoomJoinedArgs : EventArgs
        {
            public string Gamemode { get; set; }
        }

        public static event EventHandler GameInitialized;
        public static event EventHandler<RoomJoinedArgs> RoomJoined;
        public static event EventHandler<RoomJoinedArgs> RoomLeft;
    }
}
