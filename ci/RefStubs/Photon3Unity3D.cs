// Pure signature-only reference stub for headless CI compilation.
using System.Collections.Generic;
using System.Reflection;

[assembly: AssemblyVersion("4.1.8.15")]

namespace ExitGames.Client.Photon
{
    public class Hashtable : Dictionary<object, object> { }

    public class EventData
    {
        public byte Code;
        public object CustomData => default;
        public int Sender => default;
    }

    public struct SendOptions
    {
        public static readonly SendOptions SendReliable = default;
        public static readonly SendOptions SendUnreliable = default;
    }
}
