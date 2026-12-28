// Pure signature-only reference stub for headless CI compilation.
using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;

namespace Photon.Realtime
{
    public enum EventCaching : byte
    {
        DoNotCache = 0,
        MergeCache = 1,
        ReplaceCache = 2,
        RemoveCache = 3,
        AddToRoomCache = 4,
        AddToRoomCacheGlobal = 5,
        RemoveFromRoomCache = 6,
        RemoveFromRoomCacheForActorsLeft = 7
    }

    public enum ReceiverGroup : byte
    {
        Others = 0,
        All = 1,
        MasterClient = 2
    }

    public class RaiseEventOptions
    {
        public EventCaching CachingOption;
        public int[] TargetActors;
        public ReceiverGroup Receivers;
    }

    public class Player
    {
        public int ActorNumber => default;
    }

    public class RoomInfo
    {
        public Hashtable CustomProperties => default;
    }

    public class Room : RoomInfo
    {
        public Dictionary<int, Player> Players => default;
        public Player GetPlayer(int id, bool findMaster = false) => default;
    }

    public class LoadBalancingClient
    {
        public event Action<EventData> EventReceived;
    }
}
