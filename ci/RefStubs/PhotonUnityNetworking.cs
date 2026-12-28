// Pure signature-only reference stub for headless CI compilation.
using ExitGames.Client.Photon;
using Photon.Realtime;

namespace Photon.Pun
{
    public static class PhotonNetwork
    {
        public static bool InRoom => default;
        public static Room CurrentRoom => default;
        public static Player LocalPlayer => default;
        public static LoadBalancingClient NetworkingClient;

        public static bool RaiseEvent(byte eventCode, object eventContent, RaiseEventOptions raiseEventOptions, SendOptions sendOptions) => default;
    }
}
